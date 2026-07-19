using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;

namespace ViVeManager.Broker.Pipe;

public static class PipeSecurityFactory
{
    public static NamedPipeServerStream CreateCurrentUserServer(string pipeName)
    {
        var userSid = WindowsIdentity.GetCurrent().User
            ?? throw new InvalidOperationException("The current Windows user has no SID.");
        var administratorsSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var security = new PipeSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new PipeAccessRule(userSid, PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(administratorsSid, PipeAccessRights.FullControl,
            AccessControlType.Allow));

        return NamedPipeServerStreamAcl.Create(pipeName, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.WriteThrough,
            4096, 4096, security, HandleInheritability.None);
    }
}
