using ViVeManager.Core.Features;

namespace ViVeManager.Core.Mutations;

public sealed record MutationRequest(
    IReadOnlyList<uint> FeatureIds,
    FeatureOperation Operation,
    FeatureStoreSelection Stores,
    FeaturePriority Priority,
    uint Variant,
    FeaturePayloadKind PayloadKind,
    uint Payload);

public sealed record ValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
