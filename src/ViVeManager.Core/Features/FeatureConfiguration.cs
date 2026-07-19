namespace ViVeManager.Core.Features;

public sealed record FeatureConfiguration(
    uint FeatureId,
    FeatureStoreKind Store,
    FeaturePriority Priority,
    FeatureEnabledState EnabledState,
    bool IsExperiment,
    bool HasSubscriptions,
    uint Variant,
    FeaturePayloadKind PayloadKind,
    uint Payload);
