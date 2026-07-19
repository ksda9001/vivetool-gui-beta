using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;

namespace ViVeManager.Core.Tests;

[TestClass]
public sealed class MutationPlannerTests
{
    [TestMethod]
    public void Create_ExpandsBothStoresAndMapsEnableState()
    {
        var request = new MutationRequest([7], FeatureOperation.Enable, FeatureStoreSelection.Both,
            FeaturePriority.User, 3, FeaturePayloadKind.Resident, 99);

        var result = MutationPlanner.Create(request);

        Assert.AreEqual(2, result.Count);
        Assert.IsTrue(result.All(item => item.State == FeatureEnabledState.Enabled));
        CollectionAssert.AreEquivalent(
            new[] { FeatureStoreKind.Runtime, FeatureStoreKind.Boot },
            result.Select(item => item.Store).ToArray());
    }

    [TestMethod]
    public void Create_DeduplicatesAndSortsIdsWithRuntimeFirst()
    {
        var request = new MutationRequest([9, 2, 9], FeatureOperation.Reset, FeatureStoreSelection.Both,
            FeaturePriority.User, 9, FeaturePayloadKind.External, 88);

        var result = MutationPlanner.Create(request);

        CollectionAssert.AreEqual(new uint[] { 2, 2, 9, 9 }, result.Select(item => item.FeatureId).ToArray());
        Assert.AreEqual(FeatureStoreKind.Runtime, result[0].Store);
        Assert.AreEqual(FeatureStoreKind.Boot, result[1].Store);
        Assert.IsTrue(result.All(item => item.Operation == FeatureOperation.Reset));
        Assert.IsTrue(result.All(item => item.Variant == 0 && item.Payload == 0));
    }
}
