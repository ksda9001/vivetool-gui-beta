using System.IO.Pipes;
using System.Security.Principal;
using ViVeManager.Broker.Contracts;

namespace ViVeManager.Infrastructure.Broker;

public sealed class BrokerClient(
    string pipeName,
    TimeSpan connectTimeout,
    TimeSpan operationTimeout) : IBrokerClient
{
    public static BrokerClient ConnectForTests(
        string pipeName,
        TimeSpan? connectTimeout = null) =>
        new(pipeName, connectTimeout ?? TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30));

    public async Task<BrokerResponse> ExecuteAsync(
        BrokerRequest request,
        CancellationToken cancellationToken)
    {
        await using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.WriteThrough, TokenImpersonationLevel.Identification);
        using var connectSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        connectSource.CancelAfter(connectTimeout);
        try
        {
            await client.ConnectAsync(connectSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Timed out while connecting to the elevated broker.");
        }

        using var operationSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        operationSource.CancelAfter(operationTimeout);
        try
        {
            await PipeMessageCodec.WriteRequestAsync(client, request, BrokerProtocol.MaxMessageBytes,
                operationSource.Token);
            var response = await PipeMessageCodec.ReadResponseAsync(client, BrokerProtocol.MaxMessageBytes,
                operationSource.Token);
            if (response.CorrelationId != request.CorrelationId)
            {
                throw new InvalidDataException("Broker correlation ID mismatch.");
            }

            return response;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("The elevated broker operation timed out.");
        }
    }
}
