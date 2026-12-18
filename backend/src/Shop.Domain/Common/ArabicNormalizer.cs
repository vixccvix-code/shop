using System.Text;

namespace Shop.Domain.Common;

/// <summary>
/// BR-6: the one normalization both sides of search use. Its SQL twin is normalize_ar() in the
/// database, created by the AddNormalizeArFunction migration, and both are pinned by the same
/// vectors in tests/testdata/arabic-normalization-vectors.json.
///
/// Tashkeel and tatweel are dropped, alef is unified to bare alef, teh marbuta becomes heh,
/// alef maqsura becomes yeh, Arabic-Indic digits become Latin digits, and the result is lowercased.
/// Nothing here trims or collapses spaces: BR-6 does not say to, and search text is built by joining.
/// </summary>
public static class ArabicNormalizer
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);

        foreach (var character in value)
        {
            if (IsDropped(character))
            {
                continue;
            }

            builder.Append(Map(character));
        }

        return builder.ToString();
    }

    /// <summary>Tashkeel, Quranic annotation marks and the tatweel that carries no sound.</summary>
    private static bool IsDropped(char character) =>
        character is >= '\u064B' and <= '\u065F'   // fatha .. hamza below
            or '\u0670'                            // superscript alef
            or >= '\u06D6' and <= '\u06ED'         // Quranic annotation marks
            or '\u0640';                           // tatweel

    private static char Map(char character) => character switch
    {
        '\u0623' or '\u0625' or '\u0622' or '\u0671' => '\u0627', // أ إ آ ٱ -> ا
        '\u0629' => '\u0647',                                     // ة -> ه
        '\u0649' => '\u064A',                                     // ى -> ي
        >= '\u0660' and <= '\u0669' => (char)('0' + (character - '\u0660')),
        >= '\u06F0' and <= '\u06F9' => (char)('0' + (character - '\u06F0')),
        _ => char.ToLowerInvariant(character)
    };
}
