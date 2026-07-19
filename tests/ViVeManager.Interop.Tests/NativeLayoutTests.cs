using System.Runtime.InteropServices;
using Albacore.ViVe.NativeStructs;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ViVeManager.Interop.Tests;

[TestClass]
public sealed class NativeLayoutTests
{
    [TestMethod]
    public void ConfigurationStruct_HasStableTwelveByteLayout()
    {
        Assert.AreEqual(12, Marshal.SizeOf<RTL_FEATURE_CONFIGURATION>());
        Assert.AreEqual((IntPtr)0,
            Marshal.OffsetOf<RTL_FEATURE_CONFIGURATION>(nameof(RTL_FEATURE_CONFIGURATION.FeatureId)));
        Assert.AreEqual((IntPtr)4,
            Marshal.OffsetOf<RTL_FEATURE_CONFIGURATION>(nameof(RTL_FEATURE_CONFIGURATION.CompactState)));
        Assert.AreEqual((IntPtr)8,
            Marshal.OffsetOf<RTL_FEATURE_CONFIGURATION>(nameof(RTL_FEATURE_CONFIGURATION.VariantPayload)));
    }

    [TestMethod]
    public void UpdateStruct_HasExpectedSequentialLayout()
    {
        Assert.AreEqual(32, Marshal.SizeOf<RTL_FEATURE_CONFIGURATION_UPDATE>());
    }
}
