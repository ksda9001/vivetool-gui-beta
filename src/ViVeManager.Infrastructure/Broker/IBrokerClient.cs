using ViVeManager.Broker.Contracts;

namespace ViVeManager.Infrastructure.Broker;

public interface IBrokerClient
{
    Task<BrokerResponse> ExecuteAsync(BrokerRequest request, CancellationToken cancellationToken);
}
