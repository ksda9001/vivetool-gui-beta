using System.Buffers.Binary;
using System.Text.Json;

namespace ViVeManager.Broker.Contracts;

public static class PipeMessageCodec
{
    public static Task<BrokerRequest> ReadRequestAsync(
        Stream stream,
        int maxMessageBytes,
        CancellationToken cancellationToken) =>
        ReadAsync(stream, maxMessageBytes, BrokerJsonContext.Default.BrokerRequest, cancellationToken);

    public static Task<BrokerResponse> ReadResponseAsync(
        Stream stream,
        int maxMessageBytes,
        CancellationToken cancellationToken) =>
        ReadAsync(stream, maxMessageBytes, BrokerJsonContext.Default.BrokerResponse, cancellationToken);

    public static Task WriteRequestAsync(
        Stream stream,
        BrokerRequest request,
        int maxMessageBytes,
        CancellationToken cancellationToken) =>
        WriteAsync(stream, request, BrokerJsonContext.Default.BrokerRequest, maxMessageBytes, cancellationToken);

    public static Task WriteResponseAsync(
        Stream stream,
        BrokerResponse response,
        int maxMessageBytes,
        CancellationToken cancellationToken) =>
        WriteAsync(stream, response, BrokerJsonContext.Default.BrokerResponse, maxMessageBytes, cancellationToken);

    private static async Task<T> ReadAsync<T>(
        Stream stream,
        int maxMessageBytes,
        System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken)
    {
        var header = new byte[sizeof(int)];
        await stream.ReadExactlyAsync(header, cancellationToken);
        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length is < 2 || length > maxMessageBytes)
        {
            throw new InvalidDataException($"Broker frame length {length} is invalid.");
        }

        var payload = GC.AllocateUninitializedArray<byte>(length);
        await stream.ReadExactlyAsync(payload, cancellationToken);
        return JsonSerializer.Deserialize(payload, typeInfo)
            ?? throw new InvalidDataException("Broker frame contains null JSON.");
    }

    private static async Task WriteAsync<T>(
        Stream stream,
        T value,
        System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo,
        int maxMessageBytes,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(value, typeInfo);
        if (payload.Length > maxMessageBytes)
        {
            throw new InvalidDataException($"Broker message exceeds {maxMessageBytes} bytes.");
        }

        var header = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
        await stream.WriteAsync(header, cancellationToken);
        await stream.WriteAsync(payload, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}
