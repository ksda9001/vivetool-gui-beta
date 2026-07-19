using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Core;

namespace ViVeManager.Core.Tests;

[TestClass]
public sealed class ArchitectureSmokeTests
{
    [TestMethod]
    public void CoreAssembly_HasExpectedName()
    {
        Assert.AreEqual("ViVeManager.Core", typeof(CoreAssemblyMarker).Assembly.GetName().Name);
    }
}
