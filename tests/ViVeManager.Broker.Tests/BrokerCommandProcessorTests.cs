using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Broker;
using ViVeManager.Broker.Contracts;
using ViVeManager.Broker.Tests.TestSupport;
using ViVeManager.Core.Features;

namespace ViVeManager.Broker.Tests;

[TestClass]
public sealed class BrokerCommandProcessorTests
{
    [TestMethod]
    public async Task ProcessAsync_RejectsUnknownVersionWithoutTouchingStore()
    {
        var fake = new RecordingNativeStore();
        var processor = new BrokerCommandProcessor(fake);

        var response = await processor.ProcessAsync(
            new(99, Guid.NewGuid(), BrokerCommand.Mutate, []), CancellationToken.None);

        Assert.AreEqual(BrokerOutcome.Rejected, response.Outcome);
        Assert.AreEqual("protocol-version", response.Error!.Code);
        Assert.AreEqual(0, fake.ApplyCalls);
    }

    [TestMethod]
    public async Task ProcessAsync_RejectsMoreThan256Mutations()
    {
        var request = BrokerRequestFactory.Mutations(
            Enumerable.Range(1, 257).Select(BrokerTestDoubles.TestMutation).ToArray());

        var response = await new BrokerCommandProcessor(new RecordingNativeStore())
            .ProcessAsync(request, CancellationToken.None);

        Assert.AreEqual(BrokerOutcome.Rejected, response.Outcome);
    }

    [TestMethod]
    public async Task ProcessAsync_RejectsImmutablePriority()
    {
        var mutation = BrokerTestDoubles.TestMutation(1) with
        {
            Priority = FeaturePriority.ImageDefault,
        };
        var response = await new BrokerCommandProcessor(new RecordingNativeStore())
            .ProcessAsync(BrokerRequestFactory.Mutations([mutation]), CancellationToken.None);
        Assert.AreEqual(BrokerOutcome.Rejected, response.Outcome);
        Assert.AreEqual("mutation-invalid", response.Error!.Code);
    }

    [TestMethod]
    public async Task ProcessAsync_ScanReturnsLocalEntries()
    {
        var fake = new RecordingNativeStore { Runtime = [BrokerTestDoubles.TestFeature(42)] };
        var response = await new BrokerCommandProcessor(fake)
            .ProcessAsync(BrokerRequestFactory.Scan(), CancellationToken.None);
        Assert.AreEqual(BrokerOutcome.Success, response.Outcome);
        Assert.AreEqual((uint)42, response.Entries.Single().FeatureId);
    }

    [TestMethod]
    public async Task ProcessAsync_NativeFailureIsStructured()
    {
        var fake = new RecordingNativeStore { ApplyStatus = unchecked((int)0xC0000022) };
        var response = await new BrokerCommandProcessor(fake)
            .ProcessAsync(BrokerRequestFactory.Mutations([BrokerTestDoubles.TestMutation(1)]),
                CancellationToken.None);
        Assert.AreEqual(BrokerOutcome.Failed, response.Outcome);
        Assert.AreEqual(unchecked((int)0xC0000022), response.Items.Single().StatusCode);
    }
}
