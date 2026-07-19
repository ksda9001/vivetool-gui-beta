using ViVeManager.Core.Features;

namespace ViVeManager.Core.Mutations;

public sealed record FeatureMutation(
    uint FeatureId,
    FeatureStoreKind Store,
    FeaturePriority Priority,
    FeatureOperation Operation,
    FeatureEnabledState State,
    uint Variant,
    FeaturePayloadKind PayloadKind,
    uint Payload);

public sealed record MutationItemResult(
    uint FeatureId,
    FeatureStoreKind Store,
    bool Succeeded,
    int StatusCode,
    string? Message);
