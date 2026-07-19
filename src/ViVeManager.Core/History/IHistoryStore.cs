namespace ViVeManager.Core.History;

public interface IHistoryStore
{
    Task AppendAsync(OperationHistoryRecord record, CancellationToken cancellationToken);

    Task<IReadOnlyList<OperationHistoryRecord>> ReadAllAsync(CancellationToken cancellationToken);

    Task ExportAsync(string destinationPath, CancellationToken cancellationToken);

    Task ClearAsync(CancellationToken cancellationToken);
}
