using System.Runtime.InteropServices;

namespace Amphetamine;

internal static class PowerApi
{
    public const uint EsSystemRequired = 0x00000001;
    public const uint EsDisplayRequired = 0x00000002;
    public const uint EsContinuous = 0x80000000;

    private const int SystemExecutionState = 16;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);

    [DllImport("powrprof.dll")]
    private static extern uint CallNtPowerInformation(
        int informationLevel,
        IntPtr inputBuffer,
        int inputBufferLength,
        out uint outputBuffer,
        int outputBufferLength);

    public static void KeepAwake(bool keepDisplayOn)
    {
        uint flags = EsContinuous | EsSystemRequired;
        if (keepDisplayOn)
        {
            flags |= EsDisplayRequired;
        }

        uint previous = SetThreadExecutionState(flags);
        if (previous == 0)
        {
            throw new InvalidOperationException(
                "Windows refused the keep-awake request (SetThreadExecutionState).");
        }
    }

    public static void AllowSleep()
    {
        SetThreadExecutionState(EsContinuous);
    }

    public static uint? TryGetSystemExecutionState()
    {
        uint status = CallNtPowerInformation(
            SystemExecutionState,
            IntPtr.Zero,
            0,
            out uint state,
            sizeof(uint));
        return status == 0 ? state : null;
    }

    public static bool SystemPreventsSleep(uint state) =>
        (state & EsSystemRequired) != 0;

    public static bool SystemKeepsDisplayOn(uint state) =>
        (state & EsDisplayRequired) != 0;
}
