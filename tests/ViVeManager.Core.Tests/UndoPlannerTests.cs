using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;
using ViVeManager.Core.Tests.TestSupport;

namespace ViVeManager.Core.Tests;

[TestClass]
public sealed class UndoPlannerTests
{
    [TestMethod]
    public void CreateUndo_ResetsWhenNoPreviousOverrideExisted()
    {
        var record = OperationHistoryRecordFactory.SuccessWithMissingBefore(7, FeatureStoreKind.Runtime);

        var undo = UndoPlanner.Create(record);

        Assert.AreEqual(FeatureOperation.Reset, undo.Single().Operation);
    }

    [TestMethod]
    public void CreateUndo_RestoresExistingStateAndSkipsFailedItems()
    {
        var record = OperationHistoryRecordFactory.PartialSuccess();

        var undo = UndoPlanner.Create(record);

        Assert.AreEqual(1, undo.Count);
        Assert.AreEqual(FeatureOperation.Disable, undo[0].Operation);
        Assert.AreEqual((uint)5, undo[0].Variant);
        Assert.AreEqual((uint)31, undo[0].Payload);
    }
}
