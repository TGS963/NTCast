using System.Runtime.InteropServices;

namespace NTCast.Services;

/// <summary>The Win32 calls that only keyword expansion needs.</summary>
internal static partial class Native
{
    public const uint WM_XBUTTONDOWN = 0x020B, WM_IME_CONTROL = 0x0283, SMTO_ABORTIFHUNG = 0x0002;
    public const int VK_LCONTROL = 0xA2, VK_RMENU = 0xA5;

    [LibraryImport("user32")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool PeekMessageW(out Message message, nint window, uint min, uint max, uint remove);

    [LibraryImport("imm32")] public static partial nint ImmGetDefaultIMEWnd(nint window);
    [LibraryImport("user32")] public static partial nint SendMessageTimeoutW(nint window, uint message, nuint w, nint l, uint flags, uint milliseconds, out nint result);
}
