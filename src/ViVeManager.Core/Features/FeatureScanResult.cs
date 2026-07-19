namespace ViVeManager.Core.Features;

public sealed record StoreScanFailure(
    FeatureStoreKind Store,
    int StatusCode,
    string Message);

public sealed record FeatureScanResult(
    IReadOnlyList<FeatureConfiguration> Entries,
    IReadOnlyList<StoreScanFailure> Failures,
    DateTimeOffset ScannedAt);
