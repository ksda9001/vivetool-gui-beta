using Albacore.ViVe.NativeEnums;
using Albacore.ViVe.NativeStructs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;
using ViVeManager.Interop;

namespace ViVeManager.Interop.Tests;

[TestClass]
public sealed class NativeFeatureStoreMappingTests
{
    [TestMethod]
    public void MapConfiguration_PreservesCompactProperties()
    {
        var native = new RTL_FEATURE_CONFIGURATION { FeatureId = 77, CompactState = 0, VariantPayload = 9 };
        native.Priority = RTL_FEATURE_CONFIGURATION_PRIORITY.User;
        native.EnabledState = RTL_FEATURE_ENABLED_STATE.Enabled;
        native.Variant = 63;
        native.VariantPayloadKind = RTL_FEATURE_VARIANT_PAYLOAD_KIND.External;

        var mapped = NativeFeatureStore.Map(native, FeatureStoreKind.Runtime);

        Assert.AreEqual((uint)77, mapped.FeatureId);
        Assert.AreEqual(FeaturePriority.User, mapped.Priority);
        Assert.AreEqual(FeatureEnabledState.Enabled, mapped.EnabledState);
        Assert.AreEqual((uint)63, mapped.Variant);
        Assert.AreEqual((uint)9, mapped.Payload);
    }

    [TestMethod]
    public void MapUpdate_UsesResetWithoutVariantFlags()
    {
        var mutation = new FeatureMutation(42, FeatureStoreKind.Boot, FeaturePriority.User,
            FeatureOperation.Reset, FeatureEnabledState.Default, 0, FeaturePayloadKind.None, 0);

        var update = NativeFeatureStore.MapUpdate(mutation);

        Assert.AreEqual(RTL_FEATURE_CONFIGURATION_OPERATION.ResetState, update.Operation);
    }
}
