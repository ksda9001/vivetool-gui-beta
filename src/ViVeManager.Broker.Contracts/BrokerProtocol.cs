using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;

namespace ViVeManager.Broker.Contracts;

public static class BrokerProtocol
{
    public const int CurrentVersion = 1;
    public const int MaxMessageBytes = 1_048_576;
    public const int MaxMutations = 256;
}

public enum BrokerCommand
{
    Scan,
    Mutate,
}

public enum BrokerOutcome
{
    Success,
    PartialFailure,
    Failed,
    Rejected,
}

public sealed record BrokerError(string Code, string Message, int? NativeStatus = null);

public sealed record BrokerRequest(
    int ProtocolVersion,
    Guid CorrelationId,
    BrokerCommand Command,
    IReadOnlyList<FeatureMutation> Mutations);

public sealed record BrokerResponse(
    int ProtocolVersion,
    Guid CorrelationId,
    BrokerOutcome Outcome,
    IReadOnlyList<MutationItemResult> Items,
    IReadOnlyList<FeatureConfiguration> Entries,
    BrokerError? Error);
