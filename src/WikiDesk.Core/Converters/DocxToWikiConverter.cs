using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace WikiDesk.Core.Converters;

public static class DocxToWikiConverter
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

    public static string ConvertFile(string docxPath)
    {
        using var fs = File.OpenRead(docxPath);
        return ConvertStream(fs);
    }

    public static string ConvertStream(Stream docxStream)
    {
        using var archive = new ZipArchive(docxStream, ZipArchiveMode.Read, leaveOpen: true);
        var docEntry = archive.GetEntry("word/document.xml")
            ?? throw new InvalidDataException("Invalid .docx archive: missing word/document.xml.");

        var rels = LoadHyperlinkRelationships(archive);
        var numFormats = LoadNumberingFormats(archive);

        using var xmlStream = docEntry.Open();
        var xdoc = XDocument.Load(xmlStream);
        var body = xdoc.Root?.Element(W + "body");
        if (body is null)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        var prevWasList = false;

        foreach (var element in body.Elements())
        {
            if (element.Name == W + "p")
            {
                var line = ConvertParagraph(element, rels, numFormats, out var isList);
                if (string.IsNullOrWhiteSpace(line))
                {
                    if (prevWasList)
                    {
                        sb.AppendLine();
                        prevWasList = false;
                    }
                    continue;
                }

                if (isList)
                {
                    sb.AppendLine(line);
                    prevWasList = true;
                }
                else
                {
                    if (prevWasList)
                    {
                        sb.AppendLine();
                        prevWasList = false;
                    }
                    sb.AppendLine(line);
                    sb.AppendLine();
                }
            }
            else if (element.Name == W + "tbl")
            {
                if (prevWasList)
                {
                    sb.AppendLine();
                    prevWasList = false;
                }
                sb.AppendLine(ConvertTable(element, rels, numFormats));
                sb.AppendLine();
            }
        }

        return Regex.Replace(sb.ToString(), @"\n{3,}", "\n\n").Trim();
    }

    private static Dictionary<string, string> LoadHyperlinkRelationships(ZipArchive archive)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var relEntry = archive.GetEntry("word/_rels/document.xml.rels");
        if (relEntry is null) return map;

        using var s = relEntry.Open();
        var doc = XDocument.Load(s);
        foreach (var rel in doc.Root?.Elements(RelNs + "Relationship") ?? [])
        {
            var id = rel.Attribute("Id")?.Value;
            var target = rel.Attribute("Target")?.Value;
            if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target))
            {
                map[id] = target;
            }
        }

        return map;
    }

    private static Dictionary<string, bool> LoadNumberingFormats(ZipArchive archive)
    {
        // Maps numId -> isOrdered (# vs *)
        var map = new Dictionary<string, bool>();
        var entry = archive.GetEntry("word/numbering.xml");
        if (entry is null) return map;

        try
        {
            using var s = entry.Open();
            var doc = XDocument.Load(s);
            var abstractOrdered = new Dictionary<string, bool>();

            foreach (var abs in doc.Root?.Elements(W + "abstractNum") ?? [])
            {
                var absId = abs.Attribute(W + "abstractNumId")?.Value;
                var fmt = abs.Element(W + "lvl")?.Element(W + "numFmt")?.Attribute(W + "val")?.Value ?? "bullet";
                if (!string.IsNullOrEmpty(absId))
                {
                    abstractOrdered[absId] = !fmt.Equals("bullet", StringComparison.OrdinalIgnoreCase);
                }
            }

            foreach (var num in doc.Root?.Elements(W + "num") ?? [])
            {
                var numId = num.Attribute(W + "numId")?.Value;
                var absId = num.Element(W + "abstractNumId")?.Attribute(W + "val")?.Value;
                if (!string.IsNullOrEmpty(numId) && !string.IsNullOrEmpty(absId) && abstractOrdered.TryGetValue(absId, out var isOrd))
                {
                    map[numId] = isOrd;
                }
            }
        }
        catch
        {
            // Ignore malformed numbering.xml
        }

        return map;
    }

    private static string ConvertParagraph(
        XElement p,
        Dictionary<string, string> rels,
        Dictionary<string, bool> numFormats,
        out bool isList)
    {
        isList = false;
        var pPr = p.Element(W + "pPr");
        var styleVal = pPr?.Element(W + "pStyle")?.Attribute(W + "val")?.Value ?? string.Empty;

        var content = RenderParagraphRuns(p, rels).Trim();
        if (string.IsNullOrEmpty(content))
        {
            return string.Empty;
        }

        // Heading detection (Heading1..Heading6, Title)
        if (styleVal.Equals("Title", StringComparison.OrdinalIgnoreCase))
        {
            return $"= {content} =";
        }

        var hMatch = Regex.Match(styleVal, @"^(?:Heading|标题|見出し)\s*([1-6])$", RegexOptions.IgnoreCase);
        if (hMatch.Success)
        {
            var lvl = Math.Clamp(int.Parse(hMatch.Groups[1].Value), 1, 6);
            var eq = new string('=', lvl);
            return $"{eq} {content} {eq}";
        }

        // List numbering detection
        var numPr = pPr?.Element(W + "numPr");
        if (numPr is not null)
        {
            isList = true;
            var ilvlStr = numPr.Element(W + "ilvl")?.Attribute(W + "val")?.Value ?? "0";
            var numId = numPr.Element(W + "numId")?.Attribute(W + "val")?.Value ?? "1";
            _ = int.TryParse(ilvlStr, out var ilvl);
            var isOrdered = numFormats.TryGetValue(numId, out var ord) && ord;
            var ch = isOrdered ? '#' : '*';
            return $"{new string(ch, Math.Clamp(ilvl + 1, 1, 6))} {content}";
        }

        if (styleVal.Contains("Quote", StringComparison.OrdinalIgnoreCase))
        {
            return $"<blockquote>{content}</blockquote>";
        }

        return content;
    }

    private static string RenderParagraphRuns(XElement container, Dictionary<string, string> rels)
    {
        var sb = new StringBuilder();
        foreach (var child in container.Elements())
        {
            if (child.Name == W + "r")
            {
                sb.Append(RenderRun(child));
            }
            else if (child.Name == W + "hyperlink")
            {
                var rId = child.Attribute(R + "id")?.Value;
                var linkText = RenderParagraphRuns(child, rels).Trim();
                if (!string.IsNullOrEmpty(rId) && rels.TryGetValue(rId, out var url))
                {
                    sb.Append(string.IsNullOrEmpty(linkText) ? $"[{url}]" : $"[{url} {linkText}]");
                }
                else
                {
                    sb.Append(linkText);
                }
            }
        }
        return sb.ToString();
    }

    private static string RenderRun(XElement r)
    {
        var sb = new StringBuilder();
        foreach (var node in r.Elements())
        {
            if (node.Name == W + "t") sb.Append(node.Value);
            else if (node.Name == W + "tab") sb.Append('\t');
            else if (node.Name == W + "br") sb.Append("<br />");
        }

        var raw = sb.ToString();
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        var rPr = r.Element(W + "rPr");
        if (rPr is null)
        {
            return raw;
        }

        var isBold = HasToggleProp(rPr, "b");
        var isItalic = HasToggleProp(rPr, "i");
        var isUnderline = rPr.Element(W + "u") is { } u &&
                          !string.Equals(u.Attribute(W + "val")?.Value, "none", StringComparison.OrdinalIgnoreCase);
        var isStrike = HasToggleProp(rPr, "strike");
        var font = rPr.Element(W + "rFonts")?.Attribute(W + "ascii")?.Value ?? string.Empty;
        var isCode = font.Contains("Consolas", StringComparison.OrdinalIgnoreCase) ||
                     font.Contains("Courier", StringComparison.OrdinalIgnoreCase);

        if (isCode) raw = $"<code>{raw}</code>";
        if (isStrike) raw = $"<s>{raw}</s>";
        if (isUnderline) raw = $"<u>{raw}</u>";
        if (isItalic) raw = $"''{raw}''";
        if (isBold) raw = $"'''{raw}'''";
        return raw;
    }

    private static bool HasToggleProp(XElement rPr, string propName)
    {
        var el = rPr.Element(W + propName);
        if (el is null) return false;
        var val = el.Attribute(W + "val")?.Value;
        return val is null || (!val.Equals("0") && !val.Equals("false", StringComparison.OrdinalIgnoreCase));
    }

    private static string ConvertTable(
        XElement tbl,
        Dictionary<string, string> rels,
        Dictionary<string, bool> numFormats)
    {
        var sb = new StringBuilder();
        sb.AppendLine("{| class=\"wikitable\"");

        var rows = tbl.Elements(W + "tr").ToList();
        for (var rIdx = 0; rIdx < rows.Count; rIdx++)
        {
            if (rIdx > 0) sb.AppendLine("|-");
            var tr = rows[rIdx];
            var isHeader = rIdx == 0 || tr.Element(W + "trPr")?.Element(W + "tblHeader") is not null;
            var marker = isHeader ? "!" : "|";
            var sep = isHeader ? " !! " : " || ";

            var cells = tr.Elements(W + "tc").ToList();
            var hasColspan = cells.Any(tc =>
                int.TryParse(tc.Element(W + "tcPr")?.Element(W + "gridSpan")?.Attribute(W + "val")?.Value, out var span) && span > 1);

            if (!hasColspan)
            {
                var cellStrings = cells.Select(tc => RenderTableCell(tc, rels, numFormats));
                sb.AppendLine($"{marker} {string.Join(sep, cellStrings)}");
            }
            else
            {
                foreach (var tc in cells)
                {
                    var val = RenderTableCell(tc, rels, numFormats);
                    var spanStr = tc.Element(W + "tcPr")?.Element(W + "gridSpan")?.Attribute(W + "val")?.Value;
                    if (int.TryParse(spanStr, out var span) && span > 1)
                    {
                        sb.AppendLine($"{marker} colspan=\"{span}\" | {val}");
                    }
                    else
                    {
                        sb.AppendLine($"{marker} {val}");
                    }
                }
            }
        }

        sb.Append("|}");
        return sb.ToString();
    }

    private static string RenderTableCell(XElement tc, Dictionary<string, string> rels, Dictionary<string, bool> numFormats)
    {
        var parts = tc.Elements(W + "p")
            .Select(p => ConvertParagraph(p, rels, numFormats, out _).Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToList();

        return parts.Count == 0 ? " " : string.Join("<br />", parts);
    }
}
