using ViVeManager.Broker.Contracts;

namespace ViVeManager.Broker.Pipe;

public sealed class BrokerPipeHost(
    string pipeName,
    IBrokerRequestProcessor processor,
    int maxMessageBytes)
{
    public static BrokerPipeHost CreateForCurrentUser(
        string pipeName,
        IBrokerRequestProcessor processor,
        int maxMessageBytes) =>
        new(pipeName, processor, maxMessageBytes);

    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var server = PipeSecurityFactory.CreateCurrentUserServer(pipeName);
        await server.WaitForConnectionAsync(cancellationToken);
        BrokerRequest? request = null;
        try
        {
            request = await PipeMessageCodec.ReadRequestAsync(server, maxMessageBytes, cancellationToken);
            var response = await processor.ProcessAsync(request, cancellationToken);
            await PipeMessageCodec.WriteResponseAsync(server, response, maxMessageBytes, cancellationToken);
        }
        catch (Exception exception) when (request is not null && exception is not OperationCanceledException)
        {
            var response = new BrokerResponse(BrokerProtocol.CurrentVersion, request.CorrelationId,
                BrokerOutcome.Failed, [], [], new("broker-exception", exception.Message, exception.HResult));
            await PipeMessageCodec.WriteResponseAsync(server, response, maxMessageBytes, cancellationToken);
        }
    }
}
