using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Core.Features;
using ViVeManager.Core.Tests.TestSupport;

namespace ViVeManager.Core.Tests;

[TestClass]
public sealed class FeatureFilteringTests
{
    [TestMethod]
    public void Filter_MatchesNumericIdAndBasicModeHidesAdvancedFields()
    {
        var state = FeatureListState.Create([TestFeatures.Id(12345678), TestFeatures.Id(88)]);
        state.SearchText = "3456";
        CollectionAssert.AreEqual(new uint[] { 12345678 },
            state.VisibleEntries.Select(item => item.FeatureId).ToArray());
        state.Mode = UserMode.Basic;
        Assert.IsFalse(state.ShowAdvancedFields);
        state.Mode = UserMode.Advanced;
        Assert.IsTrue(state.ShowAdvancedFields);
    }

    [TestMethod]
    public void ReplaceEntries_ReappliesCurrentFilterAndStableSort()
    {
        var state = FeatureListState.Create([]);
        state.SearchText = "7";
        state.ReplaceEntries([TestFeatures.Id(70), TestFeatures.Id(17), TestFeatures.Id(2)]);
        CollectionAssert.AreEqual(new uint[] { 17, 70 },
            state.VisibleEntries.Select(item => item.FeatureId).ToArray());
    }
}
