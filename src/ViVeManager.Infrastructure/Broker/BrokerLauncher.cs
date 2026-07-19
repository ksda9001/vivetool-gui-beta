using System.ComponentModel;
using System.Diagnostics;
using ViVeManager.Broker.Contracts;

namespace ViVeManager.Infrastructure.Broker;

public enum BrokerLaunchOutcome
{
    Canceled,
    NotFound,
    Failed,
}

public sealed class BrokerLaunchException(
    BrokerLaunchOutcome outcome,
    string message,
    int? nativeError = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    public BrokerLaunchOutcome Outcome { get; } = outcome;
    public int? NativeError { get; } = nativeError;
}

public sealed class BrokerLauncher(
    string brokerPath,
    TimeSpan? connectTimeout = null,
    TimeSpan? operationTimeout = null) : IBrokerClient
{
    public async Task<BrokerResponse> ExecuteAsync(
        BrokerRequest request,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(brokerPath))
        {
            throw new BrokerLaunchException(BrokerLaunchOutcome.NotFound,
                $"The elevated broker was not found at '{brokerPath}'.");
        }

        var pipeName = "ViVeManager." + Guid.NewGuid().ToString("N");
        using var currentProcess = Process.GetCurrentProcess();
        var startInfo = new ProcessStartInfo
        {
            FileName = brokerPath,
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        startInfo.ArgumentList.Add("--pipe");
        startInfo.ArgumentList.Add(pipeName);
        startInfo.ArgumentList.Add("--parent-pid");
        startInfo.ArgumentList.Add(currentProcess.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--session-id");
        startInfo.ArgumentList.Add(currentProcess.SessionId.ToString(System.Globalization.CultureInfo.InvariantCulture));

        try
        {
            _ = Process.Start(startInfo) ?? throw new Win32Exception("Unable to start the elevated broker.");
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
        {
            throw new BrokerLaunchException(BrokerLaunchOutcome.Canceled,
                "The elevation request was canceled.", exception.NativeErrorCode, exception);
        }
        catch (Win32Exception exception)
        {
            throw new BrokerLaunchException(BrokerLaunchOutcome.Failed,
                exception.Message, exception.NativeErrorCode, exception);
        }

        return await new BrokerClient(pipeName, connectTimeout ?? TimeSpan.FromSeconds(30),
            operationTimeout ?? TimeSpan.FromSeconds(120)).ExecuteAsync(request, cancellationToken);
    }
}
