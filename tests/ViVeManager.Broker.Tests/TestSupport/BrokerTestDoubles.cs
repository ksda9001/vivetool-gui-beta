using ViVeManager.Broker.Contracts;
using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;
using ViVeManager.Interop;

namespace ViVeManager.Broker.Tests.TestSupport;

internal sealed class RecordingNativeStore : INativeFeatureStore
{
    public IReadOnlyList<FeatureConfiguration> Runtime { get; init; } = [];
    public IReadOnlyList<FeatureConfiguration> Boot { get; init; } = [];
    public int ApplyStatus { get; init; }
    public int ApplyCalls { get; private set; }
    public List<FeatureMutation> CapturedMutations { get; } = [];

    public Task<IReadOnlyList<FeatureConfiguration>> QueryAllAsync(
        FeatureStoreKind store,
        CancellationToken cancellationToken) =>
        Task.FromResult(store == FeatureStoreKind.Runtime ? Runtime : Boot);

    public Task<FeatureConfiguration?> QueryAsync(
        uint featureId,
        FeatureStoreKind store,
        CancellationToken cancellationToken) =>
        Task.FromResult((store == FeatureStoreKind.Runtime ? Runtime : Boot)
            .FirstOrDefault(item => item.FeatureId == featureId));

    public Task<IReadOnlyList<MutationItemResult>> ApplyAsync(
        IReadOnlyList<FeatureMutation> mutations,
        CancellationToken cancellationToken)
    {
        ApplyCalls++;
        CapturedMutations.AddRange(mutations);
        return Task.FromResult<IReadOnlyList<MutationItemResult>>(mutations.Select(item =>
            new MutationItemResult(item.FeatureId, item.Store, ApplyStatus == 0, ApplyStatus,
                ApplyStatus == 0 ? null : "Native failure")).ToArray());
    }
}

internal static class BrokerRequestFactory
{
    public static BrokerRequest Scan() =>
        new(BrokerProtocol.CurrentVersion, Guid.NewGuid(), BrokerCommand.Scan, []);

    public static BrokerRequest Mutations(IReadOnlyList<FeatureMutation> mutations) =>
        new(BrokerProtocol.CurrentVersion, Guid.NewGuid(), BrokerCommand.Mutate, mutations);
}

internal static class BrokerTestDoubles
{
    public static FeatureMutation TestMutation(int id) =>
        new((uint)id, FeatureStoreKind.Runtime, FeaturePriority.User, FeatureOperation.Enable,
            FeatureEnabledState.Enabled, 0, FeaturePayloadKind.None, 0);

    public static FeatureConfiguration TestFeature(uint id) =>
        new(id, FeatureStoreKind.Runtime, FeaturePriority.User, FeatureEnabledState.Default,
            false, false, 0, FeaturePayloadKind.None, 0);
}

internal sealed class EchoProcessor : IBrokerRequestProcessor
{
    public Task<BrokerResponse> ProcessAsync(BrokerRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new BrokerResponse(BrokerProtocol.CurrentVersion, request.CorrelationId,
            BrokerOutcome.Success, [], [], null));
}
