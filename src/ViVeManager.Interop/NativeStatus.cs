namespace ViVeManager.Interop;

public static class NativeStatus
{
    private const int StatusNotFound = unchecked((int)0xC0000225);
    private const int StatusObjectNameNotFound = unchecked((int)0xC0000034);

    public static bool IsNotFound(int status) =>
        status is StatusNotFound or StatusObjectNameNotFound;

    public static string Format(int status) => $"NTSTATUS 0x{unchecked((uint)status):X8}";
}
