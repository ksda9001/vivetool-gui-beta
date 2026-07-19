using System.Reflection;
using System.Runtime.InteropServices;
using ViVeManager.Core.History;
using ViVeManager.Infrastructure.Operations;

namespace ViVeManager.Infrastructure.Diagnostics;

public sealed class WindowsEnvironmentInfo : IOperationEnvironmentProvider
{
    public OperationEnvironmentSnapshot Capture()
    {
        var version = Environment.OSVersion.Version;
        var build = $"{version.Major}.{version.Minor}.{version.Build}";
        var architecture = RuntimeInformation.ProcessArchitecture.ToString();
        var appVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.0.0";
        return new(build, architecture, appVersion);
    }
}
