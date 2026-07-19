using System.Diagnostics;
using ViVeManager.Broker.Contracts;
using ViVeManager.Broker.Pipe;
using ViVeManager.Interop;

namespace ViVeManager.Broker;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (!TryReadArguments(args, out var pipeName, out var parentProcessId, out var sessionId))
        {
            return BrokerExitCodes.InvalidArguments;
        }

        try
        {
            using var parent = Process.GetProcessById(parentProcessId);
            if (parent.HasExited || parent.SessionId != sessionId ||
                Process.GetCurrentProcess().SessionId != sessionId)
            {
                return BrokerExitCodes.InvalidArguments;
            }

            using var source = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            var host = BrokerPipeHost.CreateForCurrentUser(pipeName,
                new BrokerCommandProcessor(new NativeFeatureStore()), BrokerProtocol.MaxMessageBytes);
            await host.RunOnceAsync(source.Token);
            return BrokerExitCodes.Success;
        }
        catch (OperationCanceledException)
        {
            return BrokerExitCodes.PipeFailure;
        }
        catch (Exception)
        {
            return BrokerExitCodes.ProtocolFailure;
        }
    }

    private static bool TryReadArguments(
        IReadOnlyList<string> args,
        out string pipeName,
        out int parentProcessId,
        out int sessionId)
    {
        pipeName = string.Empty;
        parentProcessId = 0;
        sessionId = -1;
        if (args.Count != 6 || args[0] != "--pipe" || args[2] != "--parent-pid" ||
            args[4] != "--session-id")
        {
            return false;
        }

        pipeName = args[1];
        return pipeName.Length is > 0 and <= 128 && pipeName.All(character =>
                   char.IsAsciiLetterOrDigit(character) || character is '.' or '-') &&
               int.TryParse(args[3], out parentProcessId) && parentProcessId > 0 &&
               int.TryParse(args[5], out sessionId) && sessionId >= 0;
    }
}
