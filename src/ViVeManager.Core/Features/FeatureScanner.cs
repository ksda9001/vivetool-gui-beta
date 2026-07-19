namespace ViVeManager.Core.Features;

public sealed class FeatureScanner(IFeatureStore featureStore)
{
    public async Task<FeatureScanResult> ScanAsync(CancellationToken cancellationToken)
    {
        var entries = new List<FeatureConfiguration>();
        var failures = new List<StoreScanFailure>();

        foreach (var store in new[] { FeatureStoreKind.Runtime, FeatureStoreKind.Boot })
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                entries.AddRange(await featureStore.QueryAllAsync(store, cancellationToken));
            }
            catch (FeatureStoreException exception)
            {
                failures.Add(new(exception.Store, exception.StatusCode, exception.Message));
            }
        }

        var ordered = entries
            .OrderBy(item => item.FeatureId)
            .ThenBy(item => item.Store)
            .ThenBy(item => item.Priority)
            .ToArray();
        return new(ordered, failures, DateTimeOffset.UtcNow);
    }
}
