using System.Runtime.InteropServices;

namespace NTCast.Services;

// The calls behind the system commands.
internal static partial class Native
{
    public const uint SHERB_NOCONFIRMATION = 0x1;

    [LibraryImport("user32", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool LockWorkStation();
    [LibraryImport("powrprof", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)] public static partial bool SetSuspendState(int hibernate, int force, int disableWakeEvents);
    [LibraryImport("shell32", StringMarshalling = StringMarshalling.Utf16)] public static partial int SHEmptyRecycleBinW(nint owner, string? rootPath, uint flags);
}
