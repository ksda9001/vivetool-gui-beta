using ViVeManager.Core.History;

namespace ViVeManager.Infrastructure.Operations;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public interface IOperationEnvironmentProvider
{
    OperationEnvironmentSnapshot Capture();
}
