using NTCast.Core.Search;

namespace NTCast.Services;

/// <summary>A window that can be switched to, as it was when the list was last read.</summary>
internal sealed record OpenWindow(nint Handle, string Title, string Program, string? ProgramPath, SearchProfile Profile);
