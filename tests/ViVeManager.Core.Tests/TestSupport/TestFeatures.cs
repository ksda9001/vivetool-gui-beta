using ViVeManager.Core.Features;

namespace ViVeManager.Core.Tests.TestSupport;

internal static class TestFeatures
{
    public static FeatureConfiguration Id(uint id) =>
        new(id, FeatureStoreKind.Runtime, FeaturePriority.User, FeatureEnabledState.Default,
            false, false, 0, FeaturePayloadKind.None, 0);
}
