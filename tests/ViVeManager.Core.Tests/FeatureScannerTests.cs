using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Core.Features;
using ViVeManager.Core.Tests.TestSupport;

namespace ViVeManager.Core.Tests;

[TestClass]
public sealed class FeatureScannerTests
{
    [TestMethod]
    public async Task ScanAsync_PreservesRuntimeWhenBootFails()
    {
        var store = new FakeFeatureStore
        {
            Runtime = [TestFeature(42, FeatureStoreKind.Runtime)],
            BootError = new FeatureStoreException(FeatureStoreKind.Boot, unchecked((int)0xC0000022), "Access denied"),
        };

        var result = await new FeatureScanner(store).ScanAsync(CancellationToken.None);

        Assert.AreEqual(1, result.Entries.Count);
        Assert.AreEqual(FeatureStoreKind.Runtime, result.Entries[0].Store);
        Assert.AreEqual(1, result.Failures.Count);
        Assert.AreEqual(FeatureStoreKind.Boot, result.Failures[0].Store);
    }

    [TestMethod]
    public async Task ScanAsync_OrdersByIdStoreAndPriority()
    {
        var store = new FakeFeatureStore
        {
            Runtime = [TestFeature(8, FeatureStoreKind.Runtime), TestFeature(2, FeatureStoreKind.Runtime)],
            Boot = [TestFeature(2, FeatureStoreKind.Boot)],
        };

        var result = await new FeatureScanner(store).ScanAsync(CancellationToken.None);

        CollectionAssert.AreEqual(new uint[] { 2, 2, 8 }, result.Entries.Select(x => x.FeatureId).ToArray());
        Assert.AreEqual(FeatureStoreKind.Boot, result.Entries[0].Store);
    }

    [TestMethod]
    public async Task ScanAsync_PropagatesCancellation()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => new FeatureScanner(new FakeFeatureStore()).ScanAsync(source.Token));
    }

    private static FeatureConfiguration TestFeature(uint id, FeatureStoreKind store) =>
        new(id, store, FeaturePriority.User, FeatureEnabledState.Default, false, false, 0,
            FeaturePayloadKind.None, 0);
}
