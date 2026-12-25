using System.Text;

namespace NTCast.Core.Snippets;

/// <summary>
/// Follows dead keys, so the text NTCast holds matches the screen: an accent waits for the next letter and joins it.
/// </summary>
public sealed class DeadKeyComposer
{
    private char? pendingAccent;

    public bool IsWaiting => pendingAccent is not null;

    /// <summary>Takes an accent key and returns what appears on screen right now, usually nothing.</summary>
    public string Accent(char accent)
    {
        if (pendingAccent is not { } earlier)
        {
            pendingAccent = accent;
            return "";
        }

        // Two accents in a row: Windows prints both.
        pendingAccent = null;
        return $"{earlier}{accent}";
    }

    /// <summary>Takes ordinary typed text and returns what appears on screen.</summary>
    public string Text(string text)
    {
        if (pendingAccent is not { } accent) return text;
        pendingAccent = null;

        if (text == " ") return accent.ToString();
        return Join(accent, text) ?? accent + text;
    }

    public void Reset() => pendingAccent = null;

    /// <summary>The single accented letter, or null when the two do not combine.</summary>
    private static string? Join(char accent, string letter)
    {
        if (letter.Length != 1 || CombiningMark(accent) is not { } mark) return null;
        if (!TypicalLayoutCombines(accent, letter[0])) return null;

        // The US-International layout types a cedilla here, not the accented c that Unicode would give.
        if (accent == '\'' && letter == "c") return "ç";
        if (accent == '\'' && letter == "C") return "Ç";

        var joined = (letter + mark).Normalize(NormalizationForm.FormC);
        return joined.Length == 1 ? joined : null;
    }

    /// <summary>Plain keyboard characters used as accents only join a few letters; "'t" stays two characters.</summary>
    private static bool TypicalLayoutCombines(char accent, char letter)
    {
        var letters = accent switch
        {
            '\'' => "aeiouycAEIOUYC",
            '"' => "aeiouyAEIOUY",
            '`' or '^' => "aeiouAEIOU",
            '~' => "anoANO",
            _ => null,
        };
        return letters?.Contains(letter) ?? true;
    }

    private static char? CombiningMark(char accent) => accent switch
    {
        '`' => '\u0300',
        '\'' or '\u00B4' => '\u0301', // apostrophe, acute
        '^' => '\u0302',
        '~' => '\u0303',
        '\u00AF' => '\u0304', // macron
        '\u02D8' => '\u0306', // breve
        '\u02D9' => '\u0307', // dot above
        '"' or '\u00A8' => '\u0308', // diaeresis
        '\u00B0' or '\u02DA' => '\u030A', // ring
        '\u02DD' => '\u030B', // double acute
        '\u02C7' => '\u030C', // caron
        '\u00B8' => '\u0327', // cedilla
        '\u02DB' => '\u0328', // ogonek
        _ => null,
    };
}
