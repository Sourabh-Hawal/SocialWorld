using System.Globalization;
using System.Text;

namespace SocialWorld.Application.Posts;

/// <summary>Hashtag identity shared by post writes and discovery queries.</summary>
public static class HashtagRules
{
    public const int MaxLength = 100;

    public static bool TryNormalize(string? value, out NormalizedHashtag hashtag)
    {
        hashtag = default;
        if (value is null)
            return false;
        var candidate = value.Trim();

        string name;
        try
        {
            name = candidate.Normalize(NormalizationForm.FormKC);
        }
        catch (ArgumentException)
        {
            // Ill-formed UTF-16 is invalid input, rather than an unhandled normalization failure.
            return false;
        }

        if (name.StartsWith('#'))
            name = name[1..];
        if (name.Length is < 1 or > MaxLength)
            return false;
        var first = true;
        foreach (var rune in name.EnumerateRunes())
        {
            if (!(first ? IsStarter(rune) : IsContinuation(rune)))
                return false;
            first = false;
        }

        var normalized = name.ToUpperInvariant();
        if (normalized.Length > MaxLength)
            return false;
        hashtag = new NormalizedHashtag(name, normalized);
        return true;
    }

    /// <summary>Extracts complete candidates; callers validate their length and deduplicate identities.</summary>
    public static IReadOnlyList<string> Extract(string? caption)
    {
        if (string.IsNullOrEmpty(caption))
            return [];
        var tags = new List<string>();
        Rune? previous = null;
        for (var offset = 0; offset < caption.Length;)
        {
            if (!Rune.TryGetRuneAt(caption, offset, out var rune))
            {
                previous = Rune.ReplacementChar;
                offset++;
                continue;
            }

            if (rune.Value == '#' && (previous is null || (!IsContinuation(previous.Value) && previous.Value.Value != '#')))
            {
                var start = offset + 1;
                var end = start;
                if (end < caption.Length && Rune.TryGetRuneAt(caption, end, out var initial) && IsStarter(initial))
                {
                    end += initial.Utf16SequenceLength;
                    previous = initial;
                    while (end < caption.Length && Rune.TryGetRuneAt(caption, end, out var next) && IsContinuation(next))
                    {
                        previous = next;
                        end += next.Utf16SequenceLength;
                    }
                    tags.Add(caption[start..end]);
                    offset = end;
                    continue;
                }
            }

            previous = rune;
            offset += rune.Utf16SequenceLength;
        }

        return tags;
    }

    private static bool IsStarter(Rune rune) => rune.Value == '_' || Rune.GetUnicodeCategory(rune) is
        UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter
        or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter or UnicodeCategory.DecimalDigitNumber
        or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber;

    private static bool IsContinuation(Rune rune) => IsStarter(rune) || Rune.GetUnicodeCategory(rune) is
        UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
}

public readonly record struct NormalizedHashtag(string Name, string NormalizedName);
