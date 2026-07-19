namespace ViVeManager.Core.Features;

public sealed class FeatureStoreException(
    FeatureStoreKind store,
    int statusCode,
    string message,
    Exception? innerException = null) : Exception(message, innerException)
{
    public FeatureStoreKind Store { get; } = store;

    public int StatusCode { get; } = statusCode;
}
