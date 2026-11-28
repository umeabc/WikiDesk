using System.Text.RegularExpressions;

namespace WikiDesk.Core.Wiki;

public sealed record OutlineItem(int Level, string Title, int LineNumber, int Offset, string AnchorId)
{
    public string IndentedDisplay => $"{new string(' ', Math.Max(0, (Level - 2) * 3))}{(Level == 1 ? "H1" : new string('•', 1))} {Title}";
}

public static partial class OutlineExtractor
{
    [GeneratedRegex(@"^(={1,6})\s*(.+?)\s*\1\s*(?:<!--.*?-->\s*)?$", RegexOptions.Compiled)]
    private static partial Regex HeadingLineRegex();

    public static IReadOnlyList<OutlineItem> Extract(string? wikitext)
    {
        if (string.IsNullOrEmpty(wikitext))
        {
            return [];
        }

        var items = new List<OutlineItem>();
        var inVerbatimBlock = false;
        var offset = 0;
        var lineNum = 0;

        var lines = wikitext.Split('\n');
        foreach (var rawLine in lines)
        {
            lineNum++;
            var line = rawLine.TrimEnd('\r');
            var lower = line.ToLowerInvariant();

            if (!inVerbatimBlock &&
                (lower.Contains("<nowiki>") || lower.Contains("<pre") || lower.Contains("<syntaxhighlight") || lower.Contains("<source")))
            {
                if (!(lower.Contains("</nowiki>") || lower.Contains("</pre>") || lower.Contains("</syntaxhighlight>") || lower.Contains("</source>")))
                {
                    inVerbatimBlock = true;
                }
                offset += rawLine.Length + 1;
                continue;
            }

            if (inVerbatimBlock)
            {
                if (lower.Contains("</nowiki>") || lower.Contains("</pre>") || lower.Contains("</syntaxhighlight>") || lower.Contains("</source>"))
                {
                    inVerbatimBlock = false;
                }
                offset += rawLine.Length + 1;
                continue;
            }

            var match = HeadingLineRegex().Match(line);
            if (match.Success)
            {
                var level = match.Groups[1].Length;
                var cleanTitle = StripInlineMarkup(match.Groups[2].Value.Trim());
                var anchor = MakeAnchorId(cleanTitle, items.Count);
                items.Add(new OutlineItem(level, cleanTitle, lineNum, offset, anchor));
            }

            offset += rawLine.Length + 1;
        }

        return items;
    }

    public static string StripInlineMarkup(string text)
    {
        var s = Regex.Replace(text, @"\[\[(?:[^|\]]+\|)?([^\]]+)\]\]", "$1");
        s = s.Replace("'''", string.Empty).Replace("''", string.Empty);
        s = Regex.Replace(s, @"<.*?>", string.Empty);
        return s.Trim();
    }

    public static string MakeAnchorId(string title, int index)
    {
        var slug = Regex.Replace(title.Trim(), @"\s+", "_");
        return string.IsNullOrEmpty(slug) ? $"section_{index}" : $"{slug}_{index}";
    }
}
