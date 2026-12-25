// Writes other scripts in Latin letters with the ICU that ships in Windows.
using System.Runtime.InteropServices;

namespace NTCast.Core.Search;

/// <summary>Opened once, on first use. Without the DLL or an export it quietly has no answer.</summary>
public sealed class Transliterator(string library)
{
    public static readonly Transliterator Shared = new("icu.dll");

    private readonly Lazy<Transform?> transform = new(() => Open(library));
    private readonly Lock gate = new();

    /// <returns>Null when Windows cannot transliterate this.</returns>
    public string? ToLatin(string text)
    {
        if (text.Length > MaximumLength || transform.Value is not { } open) return null;

        // ICU does not promise that one transform may be used by two threads at once.
        lock (gate) return Apply(open, text);
    }

    // Details

    private const string Rules = "Any-Latin; Latin-ASCII";
    private const int Forward = 0, BufferTooSmall = 15, MaximumLength = 10_000;

    private sealed record Transform(nint Handle, RunFunction Run);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint OpenFunction([MarshalAs(UnmanagedType.LPWStr)] string id, int idLength, int direction,
        nint rules, int rulesLength, nint parseError, ref int status);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    private delegate void RunFunction(nint handle, [In, Out] char[] text, ref int textLength, int textCapacity,
        int start, ref int limit, ref int status);

    private static Transform? Open(string library)
    {
        if (!NativeLibrary.TryLoad(library, typeof(Transliterator).Assembly, DllImportSearchPath.System32, out var dll)) return null;
        if (!NativeLibrary.TryGetExport(dll, "utrans_openU", out var openAddress)) return null;
        if (!NativeLibrary.TryGetExport(dll, "utrans_transUChars", out var runAddress)) return null;

        var open = Marshal.GetDelegateForFunctionPointer<OpenFunction>(openAddress);
        var status = 0;
        var handle = open(Rules, Rules.Length, Forward, 0, 0, 0, ref status);

        // ICU reports failure as a status above zero; warnings are below it.
        if (status > 0 || handle == 0) return null;
        return new Transform(handle, Marshal.GetDelegateForFunctionPointer<RunFunction>(runAddress));
    }

    private static string? Apply(Transform transform, string text)
    {
        // ICU rewrites the buffer in place, so a buffer that proves too small needs a fresh copy.
        for (var capacity = text.Length * 4 + 16; capacity <= MaximumLength * 16; capacity *= 2)
        {
            var buffer = new char[capacity];
            text.CopyTo(buffer);
            int length = text.Length, limit = text.Length, status = 0;

            transform.Run(transform.Handle, buffer, ref length, capacity, 0, ref limit, ref status);

            if (status == BufferTooSmall) continue;
            return status > 0 ? null : new string(buffer, 0, length);
        }

        return null;
    }
}
