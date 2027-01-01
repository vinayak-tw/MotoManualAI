using System.Text.RegularExpressions;

namespace MotoManualAI.Services;

public static partial class QuestionNormalizer
{
    [GeneratedRegex(@"\banti[\s-]*lock\s+breaking\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AntiLockMisspelling();

    public static string ForEmbedding(string question)
    {
        return AntiLockMisspelling().Replace(question, "anti-lock braking");
    }
}
