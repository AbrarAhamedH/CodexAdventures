using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// Word counts from card <see cref="CardData.description"/> only (not ATK/element fields).
/// Used for analytics stored in Firebase.
/// </summary>
public static class CardDescriptionWordStats
{
    private static readonly Regex StatLikeToken = new Regex(
        @"\b(ATK|DEF|HP|MP|DMG|LVL|LEVEL)\b\s*:?\s*\d*",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WordToken = new Regex(
        @"[a-z0-9']+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly HashSet<string> StopWords = BuildStopWords();

    /// <summary>Total word tokens in description text after stripping inline stat-like phrases.</summary>
    public static int CountContextWords(string description)
    {
        string cleaned = PrepareDescriptionText(description);
        int n = 0;
        foreach (Match m in WordToken.Matches(cleaned))
        {
            if (m.Length > 0)
                n++;
        }
        return n;
    }

    /// <summary>Words in description that are not common English stop words.</summary>
    public static int CountNonStopWords(string description)
    {
        string cleaned = PrepareDescriptionText(description);
        int n = 0;
        foreach (Match m in WordToken.Matches(cleaned))
        {
            string w = m.Value.ToLowerInvariant();
            if (w.Length > 0 && !StopWords.Contains(w))
                n++;
        }
        return n;
    }

    /// <summary>Stop-word tokens in description (context words minus non-stop words).</summary>
    public static int CountStopWords(string description)
    {
        int context = CountContextWords(description);
        int nonStop = CountNonStopWords(description);
        return Math.Max(0, context - nonStop);
    }

    private static string PrepareDescriptionText(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return string.Empty;
        string s = StatLikeToken.Replace(description, " ");
        return s.Trim();
    }

    private static HashSet<string> BuildStopWords()
    {
        var words = new[]
        {
            "a", "an", "the", "and", "or", "but", "if", "then", "else", "when", "at", "from", "by", "for",
            "with", "about", "against", "between", "into", "through", "during", "before", "after", "above",
            "below", "to", "of", "in", "on", "is", "are", "was", "were", "be", "been", "being", "have", "has",
            "had", "do", "does", "did", "doing", "will", "would", "could", "should", "may", "might", "must",
            "shall", "can", "need", "dare", "ought", "used", "it", "its", "this", "that", "these", "those",
            "i", "you", "he", "she", "we", "they", "them", "him", "her", "us", "me", "my", "your", "his",
            "their", "our", "as", "so", "than", "too", "very", "just", "also", "only", "own", "same", "such",
            "no", "nor", "not", "now", "here", "there", "where", "why", "how", "all", "each", "every", "both",
            "again", "further", "because",
            "although", "though", "unless", "since", "whether", "either", "neither", "within", "without"
        };
        var set = new HashSet<string>();
        foreach (string w in words)
            set.Add(w);
        return set;
    }
}
