namespace NTCast.Views;

/// <summary>Something to do that is not opening an app. Keywords are other words that find it.</summary>
internal sealed record Command(string Id, string Title, string Glyph, string[] Keywords)
{
    /// <summary>Set on system commands. NTCast's own commands are recognised by their Id.</summary>
    public Func<Task>? Perform { get; init; }

    /// <summary>Asked before performing, when there is no taking it back.</summary>
    public Question? AskFirst { get; init; }
}

/// <summary>A yes-or-cancel question.</summary>
internal sealed record Question(string Title, string Content, string YesButton);
