namespace ViVeManager.Core.Features;

public interface IFeatureStore
{
    Task<IReadOnlyList<FeatureConfiguration>> QueryAllAsync(
        FeatureStoreKind store,
        CancellationToken cancellationToken);

    Task<FeatureConfiguration?> QueryAsync(
        uint featureId,
        FeatureStoreKind store,
        CancellationToken cancellationToken);
}
