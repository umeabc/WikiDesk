using System.Text;
using System.Text.RegularExpressions;
using WikiDesk.Core.Wiki;

namespace WikiDesk.Core.Converters;

public static class MarkdownToWikiConverter
{
    public static string Convert(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var sb = new StringBuilder();
        var i = 0;

        while (i < lines.Length)
        {
            var line = lines[i];

            // Fenced code blocks ```lang ... ```
            var fenceMatch = Regex.Match(line, @"^```(\w*)\s*$");
            if (fenceMatch.Success)
            {
                var lang = fenceMatch.Groups[1].Value;
                var codeSb = new StringBuilder();
                i++;
                while (i < lines.Length && !Regex.IsMatch(lines[i], @"^```\s*$"))
                {
                    codeSb.AppendLine(lines[i]);
                    i++;
                }
                i++; // skip closing fence
                var attr = string.IsNullOrWhiteSpace(lang) ? "" : $" lang=\"{lang}\"";
                sb.AppendLine($"<syntaxhighlight{attr}>");
                sb.Append(codeSb);
                sb.AppendLine("</syntaxhighlight>");
                continue;
            }

            // GFM Pipe Table detection
            if (line.TrimStart().StartsWith('|') && i + 1 < lines.Length && IsMarkdownTableSeparator(lines[i + 1]))
            {
                var tableLines = new List<string> { line };
                var sepLine = lines[i + 1];
                i += 2;
                while (i < lines.Length && lines[i].TrimStart().StartsWith('|'))
                {
                    tableLines.Add(lines[i]);
                    i++;
                }

                var model = ParseGfmTable(tableLines, sepLine);
                sb.AppendLine(model.ToWikitext());
                continue;
            }

            // ATX Headings # .. ######
            var hMatch = Regex.Match(line, @"^(#{1,6})\s+(.+?)\s*#*\s*$");
            if (hMatch.Success)
            {
                var eq = new string('=', hMatch.Groups[1].Length);
                sb.AppendLine($"{eq} {ConvertInline(hMatch.Groups[2].Value)} {eq}");
                i++;
                continue;
            }

            // Horizontal rule
            if (Regex.IsMatch(line, @"^\s*(?:---|___|\*\*\*)\s*$"))
            {
                sb.AppendLine("----");
                i++;
                continue;
            }

            // Blockquote
            if (line.TrimStart().StartsWith('>'))
            {
                var qLines = new List<string>();
                while (i < lines.Length && lines[i].TrimStart().StartsWith('>'))
                {
                    qLines.Add(Regex.Replace(lines[i], @"^\s*>\s?", string.Empty));
                    i++;
                }
                sb.AppendLine($"<blockquote>{ConvertInline(string.Join("\n", qLines))}</blockquote>");
                continue;
            }

            // Bullet list
            var ulMatch = Regex.Match(line, @"^(\s*)[-*+]\s+(.+)$");
            if (ulMatch.Success)
            {
                var depth = (ulMatch.Groups[1].Value.Replace("\t", "  ").Length / 2) + 1;
                sb.AppendLine($"{new string('*', depth)} {ConvertInline(ulMatch.Groups[2].Value)}");
                i++;
                continue;
            }

            // Numbered list
            var olMatch = Regex.Match(line, @"^(\s*)\d+\.\s+(.+)$");
            if (olMatch.Success)
            {
                var depth = (olMatch.Groups[1].Value.Replace("\t", "  ").Length / 2) + 1;
                sb.AppendLine($"{new string('#', depth)} {ConvertInline(olMatch.Groups[2].Value)}");
                i++;
                continue;
            }

            sb.AppendLine(ConvertInline(line));
            i++;
        }

        return sb.ToString().TrimEnd();
    }

    private static bool IsMarkdownTableSeparator(string line)
    {
        var trimmed = line.Trim();
        return trimmed.StartsWith('|') && Regex.IsMatch(trimmed, @"^\|[\s:|-]+\|?$");
    }

    private static WikiTableModel ParseGfmTable(List<string> rowLines, string sepLine)
    {
        var model = new WikiTableModel { HasHeaderRow = true };
        var alignCells = SplitMdRow(sepLine);
        foreach (var ac in alignCells)
        {
            var t = ac.Trim();
            if (t.StartsWith(':') && t.EndsWith(':')) model.ColumnAlignments.Add(TableColAlign.Center);
            else if (t.EndsWith(':')) model.ColumnAlignments.Add(TableColAlign.Right);
            else if (t.StartsWith(':')) model.ColumnAlignments.Add(TableColAlign.Left);
            else model.ColumnAlignments.Add(TableColAlign.Auto);
        }

        foreach (var rl in rowLines)
        {
            model.Rows.Add(SplitMdRow(rl).Select(ConvertInline).ToList());
        }

        model.NormalizeShape();
        return model;
    }

    private static List<string> SplitMdRow(string line)
    {
        var t = line.Trim();
        if (t.StartsWith('|')) t = t[1..];
        if (t.EndsWith('|')) t = t[..^1];
        return t.Split('|').Select(c => c.Trim()).ToList();
    }

    public static string ConvertInline(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var s = text;

        // Protect inline code `...`
        var codes = new List<string>();
        s = Regex.Replace(s, @"`([^`]+)`", m =>
        {
            var idx = codes.Count;
            codes.Add($"<code>{m.Groups[1].Value}</code>");
            return $"\u0005MDC_{idx}_\u0006";
        });

        // Images ![alt](src)
        s = Regex.Replace(s, @"!\[([^\]]*)\]\(([^)]+)\)", m =>
        {
            var alt = m.Groups[1].Value.Trim();
            var src = Path.GetFileName(m.Groups[2].Value.Trim());
            return string.IsNullOrEmpty(alt) ? $"[[File:{src}|thumb]]" : $"[[File:{src}|thumb|{alt}]]";
        });

        // Links [label](target)
        s = Regex.Replace(s, @"\[([^\]]+)\]\(([^)]+)\)", m =>
        {
            var label = m.Groups[1].Value.Trim();
            var url = m.Groups[2].Value.Trim();
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return $"[{url} {label}]";
            }
            var page = url.TrimStart('/', '.').Replace(".md", "", StringComparison.OrdinalIgnoreCase);
            return page.Equals(label, StringComparison.OrdinalIgnoreCase)
                ? $"[[{label}]]"
                : $"[[{page}|{label}]]";
        });

        // Bold + Italic, Bold, Italic, Strike
        s = Regex.Replace(s, @"\*\*\*(.+?)\*\*\*", "'''''$1'''''");
        s = Regex.Replace(s, @"\*\*(.+?)\*\*", "'''$1'''");
        s = Regex.Replace(s, @"__(.+?)__", "'''$1'''");
        s = Regex.Replace(s, @"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", "''$1''");
        s = Regex.Replace(s, @"~~(.+?)~~", "<s>$1</s>");

        // Restore inline code
        s = Regex.Replace(s, "\u0005MDC_(\\d+)_\u0006", m => codes[int.Parse(m.Groups[1].Value)]);
        return s;
    }
}
