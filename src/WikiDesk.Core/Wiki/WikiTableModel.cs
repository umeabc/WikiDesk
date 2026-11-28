using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace WikiDesk.Core.Wiki;

public enum TableColAlign
{
    Auto,
    Left,
    Center,
    Right
}

public sealed class WikiTableModel
{
    public string Caption { get; set; } = string.Empty;
    public bool HasHeaderRow { get; set; } = true;
    public bool Sortable { get; set; } = false;
    public bool Collapsible { get; set; } = false;
    public bool Collapsed { get; set; } = false;
    public List<TableColAlign> ColumnAlignments { get; set; } = [];
    public List<List<string>> Rows { get; set; } = [];

    public int RowCount => Rows.Count;
    public int ColumnCount => Rows.Count == 0 ? 0 : Rows.Max(r => r.Count);

    public static WikiTableModel CreateDefault(int rows = 4, int cols = 3)
    {
        var model = new WikiTableModel
        {
            HasHeaderRow = true,
            Sortable = true
        };

        for (var c = 0; c < cols; c++)
        {
            model.ColumnAlignments.Add(TableColAlign.Auto);
        }

        var header = new List<string>();
        for (var c = 1; c <= cols; c++)
        {
            header.Add($"Header {c}");
        }
        model.Rows.Add(header);

        for (var r = 1; r < rows; r++)
        {
            var row = new List<string>();
            for (var c = 1; c <= cols; c++)
            {
                row.Add($"Cell {r},{c}");
            }
            model.Rows.Add(row);
        }

        return model;
    }

    public void NormalizeShape()
    {
        var cols = Math.Max(1, ColumnCount);
        if (Rows.Count == 0)
        {
            Rows.Add(Enumerable.Repeat(string.Empty, cols).ToList());
        }

        foreach (var row in Rows)
        {
            while (row.Count < cols)
            {
                row.Add(string.Empty);
            }
        }

        while (ColumnAlignments.Count < cols)
        {
            ColumnAlignments.Add(TableColAlign.Auto);
        }

        if (ColumnAlignments.Count > cols)
        {
            ColumnAlignments.RemoveRange(cols, ColumnAlignments.Count - cols);
        }
    }

    public string ToWikitext()
    {
        NormalizeShape();
        var sb = new StringBuilder();

        var classes = new List<string> { "wikitable" };
        if (Sortable) classes.Add("sortable");
        if (Collapsible) classes.Add("mw-collapsible");
        if (Collapsible && Collapsed) classes.Add("mw-collapsed");

        sb.AppendLine($"{{| class=\"{string.Join(' ', classes)}\"");
        if (!string.IsNullOrWhiteSpace(Caption))
        {
            sb.AppendLine($"|+ {Caption.Trim()}");
        }

        for (var r = 0; r < Rows.Count; r++)
        {
            if (r > 0)
            {
                sb.AppendLine("|-");
            }

            var isHeader = HasHeaderRow && r == 0;
            var marker = isHeader ? "!" : "|";
            var inlineSep = isHeader ? " !! " : " || ";
            var row = Rows[r];

            var hasMultilineOrAlign = row.Any(c => c.Contains('\n')) || ColumnAlignments.Any(a => a != TableColAlign.Auto);
            if (!hasMultilineOrAlign)
            {
                var escapedCells = row.Select(SanitizeCellInline);
                sb.AppendLine($"{marker} {string.Join(inlineSep, escapedCells)}");
            }
            else
            {
                for (var c = 0; c < row.Count; c++)
                {
                    var align = c < ColumnAlignments.Count ? ColumnAlignments[c] : TableColAlign.Auto;
                    var cellText = row[c]?.Trim() ?? string.Empty;
                    if (align != TableColAlign.Auto && !isHeader)
                    {
                        var cssAlign = align switch
                        {
                            TableColAlign.Left => "left",
                            TableColAlign.Center => "center",
                            TableColAlign.Right => "right",
                            _ => "left"
                        };
                        sb.AppendLine($"{marker} style=\"text-align:{cssAlign};\" | {cellText}");
                    }
                    else
                    {
                        sb.AppendLine($"{marker} {cellText}");
                    }
                }
            }
        }

        sb.Append("|}");
        return sb.ToString();
    }

    private static string SanitizeCellInline(string? cell)
    {
        if (string.IsNullOrEmpty(cell))
        {
            return " ";
        }

        return cell.Replace("\r\n", "<br />").Replace("\n", "<br />").Trim();
    }

    public static bool TryFindTableAtOffset(string wikitext, int caretOffset, out int startOffset, out int length, out WikiTableModel model)
    {
        startOffset = 0;
        length = 0;
        model = new WikiTableModel();
        if (string.IsNullOrEmpty(wikitext))
        {
            return false;
        }

        var clamped = Math.Clamp(caretOffset, 0, wikitext.Length);
        var searchFrom = Math.Min(clamped, Math.Max(0, wikitext.Length - 1));

        // Find nearest '{|' before or at caret, without crossing a '|}' between '{|' and caret
        var openIdx = wikitext.LastIndexOf("{|", searchFrom, StringComparison.Ordinal);
        if (openIdx < 0)
        {
            return false;
        }

        var depth = 0;
        var closeIdx = -1;
        for (var i = openIdx; i < wikitext.Length - 1; i++)
        {
            var two = wikitext.AsSpan(i, 2);
            if (two.SequenceEqual("{|"))
            {
                depth++;
                i++;
            }
            else if (two.SequenceEqual("|}"))
            {
                depth--;
                if (depth == 0)
                {
                    closeIdx = i + 2;
                    break;
                }
                i++;
            }
        }

        if (closeIdx < 0 || clamped > closeIdx)
        {
            return false;
        }

        startOffset = openIdx;
        length = closeIdx - openIdx;
        var slice = wikitext.Substring(startOffset, length);
        model = ParseWikitextTable(slice);
        return true;
    }

    public static WikiTableModel ParseWikitextTable(string tableWikitext)
    {
        var model = new WikiTableModel { HasHeaderRow = false };
        var lines = tableWikitext.Replace("\r\n", "\n").Split('\n');
        List<string>? currentRow = null;
        var firstRowIsHeader = false;
        var rowIndex = -1;

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (line.StartsWith("{|"))
            {
                model.Sortable = line.Contains("sortable", StringComparison.OrdinalIgnoreCase);
                model.Collapsible = line.Contains("mw-collapsible", StringComparison.OrdinalIgnoreCase);
                model.Collapsed = line.Contains("mw-collapsed", StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (line.StartsWith("|}"))
            {
                break;
            }

            if (line.StartsWith("|+"))
            {
                var cap = line[2..].Trim();
                var attrPipe = FindAttributeSeparatorPipe(cap);
                model.Caption = attrPipe >= 0 ? cap[(attrPipe + 1)..].Trim() : cap;
                continue;
            }

            if (line.StartsWith("|-"))
            {
                if (currentRow is { Count: > 0 })
                {
                    model.Rows.Add(currentRow);
                }
                currentRow = null;
                continue;
            }

            if (line.StartsWith('!') || line.StartsWith('|'))
            {
                var isHeaderLine = line.StartsWith('!');
                currentRow ??= [];
                if (model.Rows.Count == 0 && currentRow.Count == 0)
                {
                    rowIndex = 0;
                    if (isHeaderLine)
                    {
                        firstRowIsHeader = true;
                    }
                }
                else if (currentRow.Count == 0)
                {
                    rowIndex = model.Rows.Count;
                }

                var body = line[1..];
                var cells = SplitTableRowCells(body, isHeaderLine);
                foreach (var rawCell in cells)
                {
                    var colIdx = currentRow.Count;
                    var (align, cleanVal) = ExtractCellAttributesAndValue(rawCell);
                    if (align != TableColAlign.Auto)
                    {
                        while (model.ColumnAlignments.Count <= colIdx)
                        {
                            model.ColumnAlignments.Add(TableColAlign.Auto);
                        }
                        if (model.ColumnAlignments[colIdx] == TableColAlign.Auto)
                        {
                            model.ColumnAlignments[colIdx] = align;
                        }
                    }
                    currentRow.Add(cleanVal);
                }
            }
            else if (currentRow is { Count: > 0 } && !string.IsNullOrEmpty(line))
            {
                currentRow[^1] = (currentRow[^1] + "\n" + line).Trim();
            }
        }

        if (currentRow is { Count: > 0 })
        {
            model.Rows.Add(currentRow);
        }

        model.HasHeaderRow = firstRowIsHeader;
        if (model.Rows.Count == 0)
        {
            return CreateDefault(3, 3);
        }

        model.NormalizeShape();
        return model;
    }

    public static List<string> SplitTableRowCells(string lineAfterLeadChar, bool isHeaderLine)
    {
        var result = new List<string>();
        var sb = new StringBuilder();
        var linkDepth = 0;
        var tplDepth = 0;

        for (var i = 0; i < lineAfterLeadChar.Length; i++)
        {
            if (i + 1 < lineAfterLeadChar.Length)
            {
                var two = lineAfterLeadChar.AsSpan(i, 2);
                if (two.SequenceEqual("[["))
                {
                    linkDepth++;
                    sb.Append("[[");
                    i++;
                    continue;
                }
                if (two.SequenceEqual("]]") && linkDepth > 0)
                {
                    linkDepth--;
                    sb.Append("]]");
                    i++;
                    continue;
                }
                if (two.SequenceEqual("{{"))
                {
                    tplDepth++;
                    sb.Append("{{");
                    i++;
                    continue;
                }
                if (two.SequenceEqual("}}") && tplDepth > 0)
                {
                    tplDepth--;
                    sb.Append("}}");
                    i++;
                    continue;
                }

                if (linkDepth == 0 && tplDepth == 0)
                {
                    if (two.SequenceEqual("||") || (isHeaderLine && two.SequenceEqual("!!")))
                    {
                        result.Add(sb.ToString());
                        sb.Clear();
                        i++;
                        continue;
                    }
                }
            }

            sb.Append(lineAfterLeadChar[i]);
        }

        result.Add(sb.ToString());
        return result;
    }

    public static (TableColAlign Align, string Value) ExtractCellAttributesAndValue(string rawCell)
    {
        var pipeIdx = FindAttributeSeparatorPipe(rawCell);
        if (pipeIdx < 0)
        {
            return (TableColAlign.Auto, rawCell.Trim());
        }

        var attrs = rawCell[..pipeIdx].ToLowerInvariant();
        var val = rawCell[(pipeIdx + 1)..].Trim();
        var align = TableColAlign.Auto;

        if (attrs.Contains("text-align:right") || attrs.Contains("text-align: right") || attrs.Contains("align=\"right\""))
        {
            align = TableColAlign.Right;
        }
        else if (attrs.Contains("text-align:center") || attrs.Contains("text-align: center") || attrs.Contains("align=\"center\""))
        {
            align = TableColAlign.Center;
        }
        else if (attrs.Contains("text-align:left") || attrs.Contains("text-align: left") || attrs.Contains("align=\"left\""))
        {
            align = TableColAlign.Left;
        }

        return (align, val);
    }

    public static int FindAttributeSeparatorPipe(string cellContent)
    {
        var linkDepth = 0;
        var tplDepth = 0;
        for (var i = 0; i < cellContent.Length; i++)
        {
            if (i + 1 < cellContent.Length)
            {
                var two = cellContent.AsSpan(i, 2);
                if (two.SequenceEqual("[[")) { linkDepth++; i++; continue; }
                if (two.SequenceEqual("]]") && linkDepth > 0) { linkDepth--; i++; continue; }
                if (two.SequenceEqual("{{")) { tplDepth++; i++; continue; }
                if (two.SequenceEqual("}}") && tplDepth > 0) { tplDepth--; i++; continue; }
            }

            if (cellContent[i] == '|' && linkDepth == 0 && tplDepth == 0)
            {
                // Verify left side looks like HTML attributes (e.g. style=..., scope=..., align=..., colspan=..., rowspan=..., class=...)
                var prefix = cellContent[..i];
                if (prefix.Contains('='))
                {
                    return i;
                }
                return -1;
            }
        }

        return -1;
    }

    public static WikiTableModel FromDelimitedText(string text, char? explicitDelimiter = null)
    {
        var model = new WikiTableModel { HasHeaderRow = true, Sortable = false };
        if (string.IsNullOrWhiteSpace(text))
        {
            return CreateDefault(2, 2);
        }

        var normalized = text.Replace("\r\n", "\n").TrimEnd('\n');
        var delimiter = explicitDelimiter ?? DetectDelimiter(normalized);
        var parsedRows = ParseCsvOrTsv(normalized, delimiter);

        foreach (var row in parsedRows)
        {
            model.Rows.Add(row);
        }

        model.NormalizeShape();
        return model;
    }

    public static WikiTableModel? TryFromHtmlTable(string html)
    {
        if (string.IsNullOrWhiteSpace(html) || !html.Contains("<table", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        var tableNode = doc.DocumentNode.SelectSingleNode("//table");
        if (tableNode is null)
        {
            return null;
        }

        var model = new WikiTableModel { HasHeaderRow = false };
        var captionNode = tableNode.SelectSingleNode("./caption");
        if (captionNode is not null)
        {
            model.Caption = HtmlEntity.DeEntitize(captionNode.InnerText).Trim();
        }

        var trNodes = tableNode.SelectNodes(".//tr");
        if (trNodes is null || trNodes.Count == 0)
        {
            return null;
        }

        var rIdx = 0;
        foreach (var tr in trNodes)
        {
            var cellNodes = tr.SelectNodes("./th|./td");
            if (cellNodes is null || cellNodes.Count == 0)
            {
                continue;
            }

            if (rIdx == 0 && cellNodes.All(n => n.Name.Equals("th", StringComparison.OrdinalIgnoreCase)))
            {
                model.HasHeaderRow = true;
            }

            var row = new List<string>();
            foreach (var cell in cellNodes)
            {
                var text = HtmlEntity.DeEntitize(cell.InnerText)
                    .Replace("\r\n", " ")
                    .Replace("\n", " ")
                    .Trim();
                text = Regex.Replace(text, @"\s{2,}", " ");
                row.Add(text);
            }

            model.Rows.Add(row);
            rIdx++;
        }

        model.NormalizeShape();
        return model;
    }

    private static char DetectDelimiter(string text)
    {
        var firstLine = text.Split('\n')[0];
        var tabs = firstLine.Count(c => c == '\t');
        var commas = firstLine.Count(c => c == ',');
        return tabs >= commas && tabs > 0 ? '\t' : (commas > 0 ? ',' : '\t');
    }

    private static List<List<string>> ParseCsvOrTsv(string text, char delimiter)
    {
        var rows = new List<List<string>>();
        var currentRow = new List<string>();
        var currentCell = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        currentCell.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentCell.Append(ch);
                }
            }
            else
            {
                if (ch == '"' && currentCell.Length == 0)
                {
                    inQuotes = true;
                }
                else if (ch == delimiter)
                {
                    currentRow.Add(currentCell.ToString().Trim());
                    currentCell.Clear();
                }
                else if (ch == '\n')
                {
                    currentRow.Add(currentCell.ToString().Trim());
                    currentCell.Clear();
                    rows.Add(currentRow);
                    currentRow = [];
                }
                else
                {
                    currentCell.Append(ch);
                }
            }
        }

        if (currentCell.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentCell.ToString().Trim());
            rows.Add(currentRow);
        }

        return rows;
    }
}
