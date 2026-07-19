using ViVeManager.Broker.Contracts;
using ViVeManager.Core.Features;
using ViVeManager.Core.History;
using ViVeManager.Core.Mutations;
using ViVeManager.Infrastructure.Broker;
using ViVeManager.Infrastructure.Operations;

namespace ViVeManager.Infrastructure.Tests.TestSupport;

internal sealed class OperationHarness
{
    private OperationHarness(MemoryFeatureStore store, HarnessBroker broker)
    {
        Store = store;
        Broker = broker;
        var history = new MemoryHistoryStore();
        Service = new FeatureOperationService(store, broker, history,
            new FixedClock(), new FixedEnvironmentProvider());
        History = history.Records;
    }

    public MemoryFeatureStore Store { get; }
    public HarnessBroker Broker { get; }
    public FeatureOperationService Service { get; }
    public List<OperationHistoryRecord> History { get; }

    public static OperationHarness ForExistingFeature(uint id, FeatureEnabledState state)
    {
        var store = new MemoryFeatureStore();
        store.Set(Feature(id, state));
        return new(store, new HarnessBroker(store));
    }

    public static OperationHarness ForCanceledElevation(uint id)
    {
        var store = new MemoryFeatureStore();
        store.Set(Feature(id, FeatureEnabledState.Disabled));
        return new(store, new HarnessBroker(store) { CancelElevation = true });
    }

    public static OperationHarness ForScanFallback(uint id)
    {
        var store = new MemoryFeatureStore { FailAllScans = true };
        var elevated = Feature(id, FeatureEnabledState.Enabled);
        return new(store, new HarnessBroker(store) { ElevatedScanEntries = [elevated] });
    }

    private static FeatureConfiguration Feature(uint id, FeatureEnabledState state) =>
        new(id, FeatureStoreKind.Runtime, FeaturePriority.User, state, false, false,
            0, FeaturePayloadKind.None, 0);
}

internal sealed class MemoryFeatureStore : IFeatureStore
{
    private readonly Dictionary<(uint Id, FeatureStoreKind Store), FeatureConfiguration> entries = [];
    public bool FailAllScans { get; init; }

    public FeatureConfiguration Get(uint id) => entries[(id, FeatureStoreKind.Runtime)];
    public void Set(FeatureConfiguration configuration) => entries[(configuration.FeatureId, configuration.Store)] = configuration;

    public Task<IReadOnlyList<FeatureConfiguration>> QueryAllAsync(
        FeatureStoreKind store,
        CancellationToken cancellationToken)
    {
        if (FailAllScans)
        {
            throw new FeatureStoreException(store, unchecked((int)0xC0000022), "Denied");
        }

        return Task.FromResult<IReadOnlyList<FeatureConfiguration>>(
            entries.Values.Where(item => item.Store == store).ToArray());
    }

    public Task<FeatureConfiguration?> QueryAsync(
        uint featureId,
        FeatureStoreKind store,
        CancellationToken cancellationToken)
    {
        entries.TryGetValue((featureId, store), out var value);
        return Task.FromResult(value);
    }
}

internal sealed class HarnessBroker(MemoryFeatureStore store) : IBrokerClient
{
    public List<BrokerRequest> Requests { get; } = [];
    public bool CancelElevation { get; init; }
    public IReadOnlyList<FeatureConfiguration> ElevatedScanEntries { get; init; } = [];

    public Task<BrokerResponse> ExecuteAsync(BrokerRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        if (CancelElevation)
        {
            throw new BrokerLaunchException(BrokerLaunchOutcome.Canceled, "Canceled", 1223);
        }

        if (request.Command == BrokerCommand.Scan)
        {
            return Task.FromResult(new BrokerResponse(BrokerProtocol.CurrentVersion, request.CorrelationId,
                BrokerOutcome.Success, [], ElevatedScanEntries, null));
        }

        var results = new List<MutationItemResult>();
        foreach (var mutation in request.Mutations)
        {
            var current = store.QueryAsync(mutation.FeatureId, mutation.Store, cancellationToken).Result;
            if (mutation.Operation == FeatureOperation.Reset)
            {
                store.Set((current ?? new(mutation.FeatureId, mutation.Store, mutation.Priority,
                    FeatureEnabledState.Default, false, false, 0, FeaturePayloadKind.None, 0)) with
                {
                    Priority = mutation.Priority,
                    EnabledState = FeatureEnabledState.Default,
                    Variant = 0,
                    PayloadKind = FeaturePayloadKind.None,
                    Payload = 0,
                });
            }
            else
            {
                store.Set((current ?? new(mutation.FeatureId, mutation.Store, mutation.Priority,
                    mutation.State, false, false, mutation.Variant, mutation.PayloadKind, mutation.Payload)) with
                {
                    Priority = mutation.Priority,
                    EnabledState = mutation.State,
                    Variant = mutation.Variant,
                    PayloadKind = mutation.PayloadKind,
                    Payload = mutation.Payload,
                });
            }

            results.Add(new(mutation.FeatureId, mutation.Store, true, 0, null));
        }

        return Task.FromResult(new BrokerResponse(BrokerProtocol.CurrentVersion, request.CorrelationId,
            BrokerOutcome.Success, results, [], null));
    }
}

internal sealed class MemoryHistoryStore : IHistoryStore
{
    public List<OperationHistoryRecord> Records { get; } = [];
    public Task AppendAsync(OperationHistoryRecord record, CancellationToken cancellationToken)
    {
        Records.Add(record);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<OperationHistoryRecord>> ReadAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<OperationHistoryRecord>>(Records.ToArray());
    public Task ExportAsync(string destinationPath, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task ClearAsync(CancellationToken cancellationToken)
    {
        Records.Clear();
        return Task.CompletedTask;
    }
}

internal sealed class FixedClock : IClock
{
    private DateTimeOffset value = new(2026, 7, 20, 12, 0, 0, TimeSpan.Zero);
    public DateTimeOffset UtcNow => value = value.AddSeconds(1);
}

internal sealed class FixedEnvironmentProvider : IOperationEnvironmentProvider
{
    public OperationEnvironmentSnapshot Capture() => new("10.0.26100", "X64", "1.0.0");
}

internal static class TestRequests
{
    public static MutationRequest Enable(uint id) =>
        new([id], FeatureOperation.Enable, FeatureStoreSelection.Runtime, FeaturePriority.User,
            0, FeaturePayloadKind.None, 0);
}
