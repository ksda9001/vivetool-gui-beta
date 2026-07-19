using ViVeManager.Broker.Contracts;
using ViVeManager.Core.Features;
using ViVeManager.Core.History;
using ViVeManager.Core.Mutations;
using ViVeManager.Infrastructure.Broker;

namespace ViVeManager.Infrastructure.Operations;

public sealed record FeatureOperationResult(
    OperationOutcome Outcome,
    OperationHistoryRecord? Record,
    string? Error);

public sealed class FeatureOperationService(
    IFeatureStore localStore,
    IBrokerClient brokerClient,
    IHistoryStore historyStore,
    IClock clock,
    IOperationEnvironmentProvider environmentProvider)
{
    public async Task<FeatureScanResult> ScanAsync(
        bool allowElevation,
        CancellationToken cancellationToken)
    {
        var local = await new FeatureScanner(localStore).ScanAsync(cancellationToken);
        if (!allowElevation || local.Failures.Count == 0)
        {
            return local;
        }

        try
        {
            var request = new BrokerRequest(BrokerProtocol.CurrentVersion, Guid.NewGuid(),
                BrokerCommand.Scan, []);
            var response = await brokerClient.ExecuteAsync(request, cancellationToken);
            if (response.Outcome is BrokerOutcome.Success or BrokerOutcome.PartialFailure)
            {
                var failures = response.Error is null
                    ? Array.Empty<StoreScanFailure>()
                    : [new StoreScanFailure(FeatureStoreKind.Boot,
                        response.Error.NativeStatus ?? 0, response.Error.Message)];
                return new(response.Entries, failures, clock.UtcNow);
            }
        }
        catch (BrokerLaunchException)
        {
        }

        return local;
    }

    public async Task<FeatureOperationResult> ExecuteAsync(
        MutationRequest request,
        CancellationToken cancellationToken)
    {
        var validation = MutationValidator.Validate(request);
        if (!validation.IsValid)
        {
            return new(OperationOutcome.Failed, null, string.Join(" ", validation.Errors));
        }

        return await ExecuteMutationsAsync(MutationPlanner.Create(request), request.Operation, null,
            cancellationToken);
    }

    public async Task<FeatureOperationResult> UndoAsync(
        Guid historyId,
        CancellationToken cancellationToken)
    {
        var original = (await historyStore.ReadAllAsync(cancellationToken))
            .SingleOrDefault(record => record.Id == historyId);
        if (original is null)
        {
            return new(OperationOutcome.Failed, null, "The selected history record was not found.");
        }

        if (!original.CanUndo)
        {
            return new(OperationOutcome.Failed, null, "The selected history record cannot be undone.");
        }

        var mutations = UndoPlanner.Create(original);
        if (mutations.Count == 0)
        {
            return new(OperationOutcome.Failed, null, "The selected history record has no successful changes.");
        }

        return await ExecuteMutationsAsync(mutations, mutations[0].Operation, original.Id, cancellationToken);
    }

    private async Task<FeatureOperationResult> ExecuteMutationsAsync(
        IReadOnlyList<FeatureMutation> mutations,
        FeatureOperation operation,
        Guid? undoesRecordId,
        CancellationToken cancellationToken)
    {
        var startedAt = clock.UtcNow;
        var before = await CaptureAsync(mutations, cancellationToken);
        BrokerResponse? response = null;
        BrokerLaunchException? launchException = null;

        try
        {
            response = await brokerClient.ExecuteAsync(new(BrokerProtocol.CurrentVersion, Guid.NewGuid(),
                BrokerCommand.Mutate, mutations), cancellationToken);
        }
        catch (BrokerLaunchException exception)
        {
            launchException = exception;
        }

        if (launchException is not null)
        {
            var outcome = launchException.Outcome == BrokerLaunchOutcome.Canceled
                ? OperationOutcome.Canceled
                : OperationOutcome.Failed;
            var failedItems = mutations.Select(mutation => new OperationHistoryItem(mutation,
                before[(mutation.FeatureId, mutation.Store)].Configuration, null,
                new(mutation.FeatureId, mutation.Store, false, launchException.NativeError ?? launchException.HResult,
                    launchException.Message))).ToArray();
            var canceledRecord = CreateRecord(startedAt, operation, outcome, failedItems,
                canUndo: false, undoesRecordId, launchException.Message);
            await historyStore.AppendAsync(canceledRecord, cancellationToken);
            return new(outcome, canceledRecord, launchException.Message);
        }

        var responseByKey = response!.Items.ToDictionary(item => (item.FeatureId, item.Store));
        var historyItems = new List<OperationHistoryItem>(mutations.Count);
        foreach (var mutation in mutations)
        {
            var key = (mutation.FeatureId, mutation.Store);
            var result = responseByKey.GetValueOrDefault(key) ?? new MutationItemResult(
                mutation.FeatureId, mutation.Store, false, -1, "The broker omitted this mutation result.");
            FeatureConfiguration? after = null;
            if (result.Succeeded)
            {
                try
                {
                    after = await localStore.QueryAsync(mutation.FeatureId, mutation.Store, cancellationToken);
                }
                catch (FeatureStoreException)
                {
                }
            }

            historyItems.Add(new(mutation, before[key].Configuration, after, result));
        }

        var outcomeFromBroker = response.Outcome switch
        {
            BrokerOutcome.Success => OperationOutcome.Success,
            BrokerOutcome.PartialFailure => OperationOutcome.PartialFailure,
            BrokerOutcome.Failed or BrokerOutcome.Rejected => OperationOutcome.Failed,
            _ => OperationOutcome.Failed,
        };
        var canUndo = historyItems.Any(item =>
            item.Result.Succeeded && before[(item.Mutation.FeatureId, item.Mutation.Store)].Captured);
        var record = CreateRecord(startedAt, operation, outcomeFromBroker, historyItems, canUndo,
            undoesRecordId, response.Error?.Message);
        await historyStore.AppendAsync(record, cancellationToken);
        return new(outcomeFromBroker, record, response.Error?.Message);
    }

    private async Task<Dictionary<(uint, FeatureStoreKind), CapturedConfiguration>> CaptureAsync(
        IEnumerable<FeatureMutation> mutations,
        CancellationToken cancellationToken)
    {
        var captured = new Dictionary<(uint, FeatureStoreKind), CapturedConfiguration>();
        foreach (var mutation in mutations)
        {
            var key = (mutation.FeatureId, mutation.Store);
            try
            {
                captured[key] = new(await localStore.QueryAsync(mutation.FeatureId, mutation.Store,
                    cancellationToken), true);
            }
            catch (FeatureStoreException)
            {
                captured[key] = new(null, false);
            }
        }

        return captured;
    }

    private OperationHistoryRecord CreateRecord(
        DateTimeOffset startedAt,
        FeatureOperation operation,
        OperationOutcome outcome,
        IReadOnlyList<OperationHistoryItem> items,
        bool canUndo,
        Guid? undoesRecordId,
        string? error) =>
        new(1, Guid.NewGuid(), startedAt, clock.UtcNow, operation, outcome, items,
            environmentProvider.Capture(), canUndo, undoesRecordId, error);

    private sealed record CapturedConfiguration(FeatureConfiguration? Configuration, bool Captured);
}
