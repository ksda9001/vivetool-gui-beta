using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Core.Features;
using ViVeManager.Core.History;
using ViVeManager.Infrastructure.Tests.TestSupport;

namespace ViVeManager.Infrastructure.Tests;

[TestClass]
public sealed class FeatureOperationServiceTests
{
    [TestMethod]
    public async Task ExecuteAsync_CapturesBeforeRunsBrokerRescansAndAppendsHistory()
    {
        var harness = OperationHarness.ForExistingFeature(42, FeatureEnabledState.Disabled);

        var result = await harness.Service.ExecuteAsync(TestRequests.Enable(42), CancellationToken.None);

        Assert.AreEqual(OperationOutcome.Success, result.Outcome);
        Assert.AreEqual(1, harness.Broker.Requests.Count);
        Assert.AreEqual(FeatureEnabledState.Disabled,
            harness.History.Single().Items.Single().Before!.EnabledState);
        Assert.AreEqual(FeatureEnabledState.Enabled,
            harness.History.Single().Items.Single().After!.EnabledState);
        Assert.IsTrue(harness.History.Single().CanUndo);
    }

    [TestMethod]
    public async Task ExecuteAsync_UacCanceledAppendsCanceledAttemptNotSuccess()
    {
        var harness = OperationHarness.ForCanceledElevation(42);

        var result = await harness.Service.ExecuteAsync(TestRequests.Enable(42), CancellationToken.None);

        Assert.AreEqual(OperationOutcome.Canceled, result.Outcome);
        Assert.AreEqual(OperationOutcome.Canceled, harness.History.Single().Outcome);
        Assert.IsFalse(harness.History.Single().CanUndo);
    }

    [TestMethod]
    public async Task UndoAsync_AppendsNewRecordLinkedToOriginal()
    {
        var harness = OperationHarness.ForExistingFeature(42, FeatureEnabledState.Disabled);
        var first = await harness.Service.ExecuteAsync(TestRequests.Enable(42), CancellationToken.None);

        var undo = await harness.Service.UndoAsync(first.Record!.Id, CancellationToken.None);

        Assert.AreEqual(OperationOutcome.Success, undo.Outcome);
        Assert.AreEqual(first.Record.Id, undo.Record!.UndoesRecordId);
        Assert.AreEqual(FeatureEnabledState.Disabled, harness.Store.Get(42).EnabledState);
        Assert.AreEqual(2, harness.History.Count);
    }

    [TestMethod]
    public async Task ScanAsync_FallsBackToElevatedScanWhenRequested()
    {
        var harness = OperationHarness.ForScanFallback(55);
        var result = await harness.Service.ScanAsync(allowElevation: true, CancellationToken.None);
        Assert.AreEqual((uint)55, result.Entries.Single().FeatureId);
        Assert.AreEqual(1, harness.Broker.Requests.Count);
    }

    [TestMethod]
    public async Task ScanAsync_DoesNotStartBrokerWhenElevationIsDisabled()
    {
        var harness = OperationHarness.ForScanFallback(55);

        var result = await harness.Service.ScanAsync(allowElevation: false, CancellationToken.None);

        Assert.IsEmpty(result.Entries);
        Assert.HasCount(2, result.Failures);
        Assert.IsEmpty(harness.Broker.Requests);
    }
}
