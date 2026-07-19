namespace ViVeManager.Infrastructure.History;

public sealed class HistoryCorruptException(string message, Exception innerException)
    : Exception(message, innerException);
