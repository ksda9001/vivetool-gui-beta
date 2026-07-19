using System.Text;
using System.Text.Json;
using ViVeManager.Core.History;

namespace ViVeManager.Infrastructure.History;

public sealed class JsonLinesHistoryStore(string path) : IHistoryStore, IDisposable
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);
    private readonly SemaphoreSlim gate = new(1, 1);
    private bool disposed;

    public async Task AppendAsync(OperationHistoryRecord record, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentNullException.ThrowIfNull(record);
        await gate.WaitAsync(cancellationToken);
        try
        {
            EnsureParentDirectory();
            var json = JsonSerializer.Serialize(record, HistoryJsonContext.Default.OperationHistoryRecord);
            await using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read,
                4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var bytes = Utf8WithoutBom.GetBytes(json + Environment.NewLine);
            await stream.WriteAsync(bytes, cancellationToken);
            await stream.FlushAsync(cancellationToken);
            stream.Flush(flushToDisk: true);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<IReadOnlyList<OperationHistoryRecord>> ReadAllAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(path))
            {
                return [];
            }

            var lines = (await File.ReadAllLinesAsync(path, cancellationToken))
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .ToArray();
            var records = new List<OperationHistoryRecord>(lines.Length);
            for (var index = 0; index < lines.Length; index++)
            {
                try
                {
                    var record = JsonSerializer.Deserialize(lines[index], HistoryJsonContext.Default.OperationHistoryRecord)
                        ?? throw new JsonException("History line deserialized to null.");
                    if (record.SchemaVersion != 1)
                    {
                        throw new JsonException($"Unsupported history schema version {record.SchemaVersion}.");
                    }

                    records.Add(record);
                }
                catch (JsonException) when (index == lines.Length - 1)
                {
                    await RecoverMalformedTailAsync(records, cancellationToken);
                    return records;
                }
                catch (JsonException exception)
                {
                    throw new HistoryCorruptException($"History line {index + 1} is malformed.", exception);
                }
            }

            return records;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ExportAsync(string destinationPath, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var parent = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(parent))
            {
                Directory.CreateDirectory(parent);
            }

            if (File.Exists(path))
            {
                await using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                    81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
                await using var destination = new FileStream(destinationPath, FileMode.Create, FileAccess.Write,
                    FileShare.None, 81920, FileOptions.Asynchronous);
                await source.CopyToAsync(destination, cancellationToken);
                await destination.FlushAsync(cancellationToken);
                destination.Flush(flushToDisk: true);
            }
            else
            {
                await File.WriteAllTextAsync(destinationPath, string.Empty, Utf8WithoutBom, cancellationToken);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ClearAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await gate.WaitAsync(cancellationToken);
        try
        {
            File.Delete(path);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        gate.Dispose();
    }

    private void EnsureParentDirectory()
    {
        var parent = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(parent))
        {
            Directory.CreateDirectory(parent);
        }
    }

    private async Task RecoverMalformedTailAsync(
        IReadOnlyList<OperationHistoryRecord> records,
        CancellationToken cancellationToken)
    {
        var recoveredPath = path + ".recovered";
        File.Copy(path, recoveredPath, overwrite: true);
        var replacementPath = path + ".tmp";
        var validLines = records.Select(record =>
            JsonSerializer.Serialize(record, HistoryJsonContext.Default.OperationHistoryRecord));
        await File.WriteAllTextAsync(replacementPath,
            string.Join(Environment.NewLine, validLines) + (records.Count > 0 ? Environment.NewLine : string.Empty),
            Utf8WithoutBom, cancellationToken);
        File.Move(replacementPath, path, overwrite: true);
    }
}
