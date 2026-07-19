using ViVeManager.Core.Features;

namespace ViVeManager.Core.Tests.TestSupport;

internal sealed class FakeFeatureStore : IFeatureStore
{
    public IReadOnlyList<FeatureConfiguration> Runtime { get; init; } = [];

    public IReadOnlyList<FeatureConfiguration> Boot { get; init; } = [];

    public FeatureStoreException? RuntimeError { get; init; }

    public FeatureStoreException? BootError { get; init; }

    public List<(uint FeatureId, FeatureStoreKind Store)> QueryCalls { get; } = [];

    public Task<IReadOnlyList<FeatureConfiguration>> QueryAllAsync(
        FeatureStoreKind store,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var error = store == FeatureStoreKind.Runtime ? RuntimeError : BootError;
        if (error is not null)
        {
            throw error;
        }

        return Task.FromResult(store == FeatureStoreKind.Runtime ? Runtime : Boot);
    }

    public Task<FeatureConfiguration?> QueryAsync(
        uint featureId,
        FeatureStoreKind store,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        QueryCalls.Add((featureId, store));
        return Task.FromResult((store == FeatureStoreKind.Runtime ? Runtime : Boot)
            .FirstOrDefault(item => item.FeatureId == featureId));
    }
}
