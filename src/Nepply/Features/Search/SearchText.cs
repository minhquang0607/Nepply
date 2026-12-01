using System.Globalization;
using System.Text;

namespace Nepply.Services;

internal static class SearchText
{
    private static readonly char[] TokenSeparators = [' ', '-', '_', '.', '/', '\\', '(', ')', '[', ']'];

    internal static string Normalize(string text)
    {
        var result = new StringBuilder(text.Length);
        string decomposed;
        try { decomposed = text.Normalize(NormalizationForm.FormD); }
        catch (ArgumentException)
        {
            // Shell metadata can contain unpaired UTF-16 surrogates. Repair only
            // the search projection; never rewrite the file's actual identity.
            var valid = new StringBuilder(text.Length);
            foreach (var rune in text.EnumerateRunes()) valid.Append(rune.ToString());
            decomposed = valid.ToString().Normalize(NormalizationForm.FormD);
        }
        foreach (char c in decomposed.ToLowerInvariant())
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                result.Append(c == 'đ' ? 'd' : char.IsWhiteSpace(c) ? ' ' : c);
        return result.ToString();
    }

    internal static string[] Words(string query) => Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    internal static bool Matches(string name, IReadOnlyList<string> words) => Score(name, words) > 0;

    // Exact (1000) > Prefix (800) > Acronym (650) > Word-Boundary Prefix (450) > Substring (250) > Damerau-Levenshtein <= 1 (100).
    internal static int Score(string name, IReadOnlyList<string> words)
    {
        if (words.Count == 0) return 1;
        string normalized = Normalize(name).Trim();
        if (normalized.Length == 0) return 0;

        string[] tokens = normalized.Split(TokenSeparators, StringSplitOptions.RemoveEmptyEntries);
        string acronym = BuildAcronym(tokens);

        if (words.Count == 1)
        {
            string q = words[0];
            if (string.Equals(normalized, q, StringComparison.Ordinal)) return 1000;
            if (normalized.StartsWith(q, StringComparison.Ordinal)) return 800;
            if (q.Length >= 2 && acronym.Length >= 2 && acronym.StartsWith(q, StringComparison.Ordinal)) return 650;
        }

        int total = 0;
        foreach (string word in words)
        {
            int best = ScoreWord(normalized, tokens, acronym, word, words.Count == 1);
            if (best <= 0) return 0;
            total += best;
        }
        return total / words.Count;
    }

    private static int ScoreWord(string normalized, string[] tokens, string acronym, string word, bool allowAcronym)
    {
        foreach (string token in tokens)
        {
            if (string.Equals(token, word, StringComparison.Ordinal)) return 500;
        }
        foreach (string token in tokens)
        {
            if (token.StartsWith(word, StringComparison.Ordinal)) return 450;
        }
        if (allowAcronym && word.Length >= 2 && acronym.Length >= 2 && acronym.StartsWith(word, StringComparison.Ordinal))
        {
            return 650;
        }
        if (normalized.Contains(word, StringComparison.Ordinal))
        {
            return 250;
        }
        // Single-edit / adjacent-transposition tolerance only for words of >= 4 chars so short tokens never over-match.
        if (word.Length >= 4)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (token.Length >= 4 && DamerauLevenshteinAtMostOne(token, word)) return 100;
            }
        }
        return 0;
    }

    private static string BuildAcronym(string[] tokens)
    {
        if (tokens.Length < 2) return "";
        Span<char> chars = tokens.Length <= 32 ? stackalloc char[tokens.Length] : new char[tokens.Length];
        int count = 0;
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i];
            if (token.Length > 0 && char.IsLetterOrDigit(token[0])) chars[count++] = token[0];
        }
        return count >= 2 ? new string(chars[..count]) : "";
    }

    internal static bool DamerauLevenshteinAtMostOne(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
    {
        int lenDiff = a.Length - b.Length;
        if (lenDiff is < -1 or > 1) return false;
        if (a.SequenceEqual(b)) return true;

        int prefix = 0;
        int minLen = Math.Min(a.Length, b.Length);
        while (prefix < minLen && a[prefix] == b[prefix]) prefix++;

        if (lenDiff == 0)
        {
            // Either one substitution at `prefix`, or one adjacent transposition at `prefix` and `prefix + 1`.
            if (prefix + 1 == a.Length) return true;
            if (a[(prefix + 1)..].SequenceEqual(b[(prefix + 1)..])) return true;
            return prefix + 1 < a.Length
                && a[prefix] == b[prefix + 1]
                && a[prefix + 1] == b[prefix]
                && a[(prefix + 2)..].SequenceEqual(b[(prefix + 2)..]);
        }

        ReadOnlySpan<char> longer = lenDiff > 0 ? a : b;
        ReadOnlySpan<char> shorter = lenDiff > 0 ? b : a;
        return longer[(prefix + 1)..].SequenceEqual(shorter[prefix..]);
    }
}
