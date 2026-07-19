using ViVeManager.Broker.Contracts;
using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;
using ViVeManager.Interop;

namespace ViVeManager.Broker;

public interface IBrokerRequestProcessor
{
    Task<BrokerResponse> ProcessAsync(BrokerRequest request, CancellationToken cancellationToken);
}

public sealed class BrokerCommandProcessor(INativeFeatureStore nativeStore) : IBrokerRequestProcessor
{
    public async Task<BrokerResponse> ProcessAsync(
        BrokerRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.ProtocolVersion != BrokerProtocol.CurrentVersion)
        {
            return Reject(request, "protocol-version", "Unsupported broker protocol version.");
        }

        if (request.CorrelationId == Guid.Empty)
        {
            return Reject(request, "correlation-id", "A nonempty correlation ID is required.");
        }

        if (!Enum.IsDefined(request.Command))
        {
            return Reject(request, "command", "The requested command is not allowed.");
        }

        return request.Command switch
        {
            BrokerCommand.Scan => await ScanAsync(request, cancellationToken),
            BrokerCommand.Mutate => await MutateAsync(request, cancellationToken),
            _ => Reject(request, "command", "The requested command is not allowed."),
        };
    }

    private async Task<BrokerResponse> ScanAsync(
        BrokerRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Mutations.Count != 0)
        {
            return Reject(request, "scan-payload", "Scan requests cannot contain mutations.");
        }

        var result = await new FeatureScanner(nativeStore).ScanAsync(cancellationToken);
        var outcome = result.Failures.Count == 0 ? BrokerOutcome.Success : BrokerOutcome.PartialFailure;
        var error = result.Failures.Count == 0
            ? null
            : new BrokerError("scan-partial", string.Join("; ", result.Failures.Select(failure =>
                $"{failure.Store}: {failure.Message}")));
        return new(BrokerProtocol.CurrentVersion, request.CorrelationId, outcome, [], result.Entries, error);
    }

    private async Task<BrokerResponse> MutateAsync(
        BrokerRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Mutations.Count is < 1 or > BrokerProtocol.MaxMutations)
        {
            return Reject(request, "mutation-count", "Mutation requests must contain 1 to 256 items.");
        }

        foreach (var mutation in request.Mutations)
        {
            var validation = Validate(mutation);
            if (!validation.IsValid)
            {
                return Reject(request, "mutation-invalid", string.Join(" ", validation.Errors));
            }
        }

        try
        {
            var items = await nativeStore.ApplyAsync(request.Mutations, cancellationToken);
            var succeeded = items.Count(item => item.Succeeded);
            var outcome = succeeded switch
            {
                0 => BrokerOutcome.Failed,
                _ when succeeded == items.Count => BrokerOutcome.Success,
                _ => BrokerOutcome.PartialFailure,
            };
            var error = outcome == BrokerOutcome.Success
                ? null
                : new BrokerError("native-failure", "One or more Feature Store changes failed.",
                    items.FirstOrDefault(item => !item.Succeeded)?.StatusCode);
            return new(BrokerProtocol.CurrentVersion, request.CorrelationId, outcome, items, [], error);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new(BrokerProtocol.CurrentVersion, request.CorrelationId, BrokerOutcome.Failed, [], [],
                new("native-exception", exception.Message, exception.HResult));
        }
    }

    private static ValidationResult Validate(FeatureMutation mutation)
    {
        var stores = mutation.Store switch
        {
            FeatureStoreKind.Runtime => FeatureStoreSelection.Runtime,
            FeatureStoreKind.Boot => FeatureStoreSelection.Boot,
            _ => FeatureStoreSelection.None,
        };
        var result = MutationValidator.Validate(new([mutation.FeatureId], mutation.Operation, stores,
            mutation.Priority, mutation.Variant, mutation.PayloadKind, mutation.Payload));
        var errors = result.Errors.ToList();
        var expectedState = mutation.Operation switch
        {
            FeatureOperation.Enable => FeatureEnabledState.Enabled,
            FeatureOperation.Disable => FeatureEnabledState.Disabled,
            FeatureOperation.Reset => FeatureEnabledState.Default,
            _ => (FeatureEnabledState)uint.MaxValue,
        };
        if (mutation.State != expectedState)
        {
            errors.Add("Mutation state does not match its operation.");
        }

        if (mutation.Operation == FeatureOperation.Reset &&
            (mutation.Variant != 0 || mutation.PayloadKind != FeaturePayloadKind.None || mutation.Payload != 0))
        {
            errors.Add("Reset mutations cannot contain variant or payload values.");
        }

        return new(errors);
    }

    private static BrokerResponse Reject(BrokerRequest request, string code, string message) =>
        new(BrokerProtocol.CurrentVersion, request.CorrelationId, BrokerOutcome.Rejected, [], [],
            new(code, message));
}
