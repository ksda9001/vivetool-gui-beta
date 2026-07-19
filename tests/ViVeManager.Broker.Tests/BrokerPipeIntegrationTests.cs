using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Broker;
using ViVeManager.Broker.Contracts;
using ViVeManager.Broker.Pipe;
using ViVeManager.Broker.Tests.TestSupport;
using ViVeManager.Infrastructure.Broker;

namespace ViVeManager.Broker.Tests;

[TestClass]
public sealed class BrokerPipeIntegrationTests
{
    [TestMethod]
    public async Task HostAndClient_RoundTripOneRequestThenHostStops()
    {
        var pipeName = "ViVeManager.Tests." + Guid.NewGuid().ToString("N");
        var host = BrokerPipeHost.CreateForCurrentUser(pipeName, new EchoProcessor(),
            BrokerProtocol.MaxMessageBytes);
        var hostTask = host.RunOnceAsync(CancellationToken.None);
        var request = BrokerRequestFactory.Scan();
        var response = await BrokerClient.ConnectForTests(pipeName)
            .ExecuteAsync(request, CancellationToken.None);

        await hostTask;

        Assert.AreEqual(BrokerOutcome.Success, response.Outcome);
        Assert.AreEqual(request.CorrelationId, response.CorrelationId);
        await Assert.ThrowsExactlyAsync<TimeoutException>(() =>
            BrokerClient.ConnectForTests(pipeName, TimeSpan.FromMilliseconds(150))
                .ExecuteAsync(BrokerRequestFactory.Scan(), CancellationToken.None));
    }

    [TestMethod]
    public async Task Codec_RejectsOversizeFrameBeforeAllocatingPayload()
    {
        await using var stream = new MemoryStream();
        await stream.WriteAsync(BitConverter.GetBytes(BrokerProtocol.MaxMessageBytes + 1));
        stream.Position = 0;
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() =>
            PipeMessageCodec.ReadRequestAsync(stream, BrokerProtocol.MaxMessageBytes, CancellationToken.None));
    }
}
