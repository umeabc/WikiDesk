using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using WikiDesk.Core.Wiki;

namespace WikiDesk.Core.Converters;

public static class HtmlToWikiConverter
{
    public static string Convert(string? rawHtml)
    {
        if (string.IsNullOrWhiteSpace(rawHtml))
        {
            return string.Empty;
        }

        var cleaned = ExtractClipboardFragment(rawHtml);
        var doc = new HtmlDocument();
        doc.LoadHtml(cleaned);

        var root = doc.DocumentNode.SelectSingleNode("//body") ?? doc.DocumentNode;
        var sb = new StringBuilder();
        ConvertChildren(root, sb, listPrefix: string.Empty);

        var output = sb.ToString();
        output = Regex.Replace(output, @"\r\n", "\n");
        output = Regex.Replace(output, @"\n{3,}", "\n\n");
        return output.Trim();
    }

    public static string ExtractClipboardFragment(string input)
    {
        const string startMarker = "<!--StartFragment-->";
        const string endMarker = "<!--EndFragment-->";
        var sIdx = input.IndexOf(startMarker, StringComparison.OrdinalIgnoreCase);
        var eIdx = input.IndexOf(endMarker, StringComparison.OrdinalIgnoreCase);
        if (sIdx >= 0 && eIdx > sIdx)
        {
            return input[(sIdx + startMarker.Length)..eIdx];
        }

        // Strip CF_HTML header lines if no fragment markers exist
        var htmlStart = input.IndexOf('<');
        if (htmlStart > 0 && input.StartsWith("Version:", StringComparison.OrdinalIgnoreCase))
        {
            return input[htmlStart..];
        }

        return input;
    }

    private static void ConvertChildren(HtmlNode parent, StringBuilder sb, string listPrefix)
    {
        foreach (var node in parent.ChildNodes)
        {
            ConvertNode(node, sb, listPrefix);
        }
    }

    private static void ConvertNode(HtmlNode node, StringBuilder sb, string listPrefix)
    {
        if (node.NodeType == HtmlNodeType.Comment)
        {
            return;
        }

        if (node.NodeType == HtmlNodeType.Text)
        {
            var text = HtmlEntity.DeEntitize(node.InnerText);
            text = Regex.Replace(text, @"[\r\n\t]+", " ");
            if (!string.IsNullOrWhiteSpace(text))
            {
                sb.Append(text);
            }
            else if (text.Length > 0 && sb.Length > 0 && !char.IsWhiteSpace(sb[^1]))
            {
                sb.Append(' ');
            }
            return;
        }

        var tag = node.Name.ToLowerInvariant();
        if (tag is "script" or "style" or "head" or "meta" or "link")
        {
            return;
        }

        switch (tag)
        {
            case "h1":
            case "h2":
            case "h3":
            case "h4":
            case "h5":
            case "h6":
            {
                var lvl = tag[1] - '0';
                var eq = new string('=', lvl);
                var inner = RenderInlineNodeContent(node).Trim();
                if (!string.IsNullOrEmpty(inner))
                {
                    EnsureBlankLine(sb);
                    sb.AppendLine($"{eq} {inner} {eq}");
                }
                break;
            }
            case "p":
            case "div":
            {
                // If div just wraps block elements (table/ul/h2), recurse directly
                if (tag == "div" && node.SelectSingleNode("./table|./ul|./ol|./h1|./h2|./h3|./p") is not null)
                {
                    ConvertChildren(node, sb, listPrefix);
                    break;
                }
                EnsureNewLine(sb);
                ConvertChildren(node, sb, listPrefix);
                sb.Append("\n\n");
                break;
            }
            case "br":
                sb.Append("<br />");
                break;
            case "hr":
                EnsureBlankLine(sb);
                sb.AppendLine("----");
                break;
            case "b":
            case "strong":
            {
                var inner = RenderInlineNodeContent(node).Trim();
                if (!string.IsNullOrEmpty(inner)) sb.Append($"'''{inner}'''");
                break;
            }
            case "i":
            case "em":
            {
                var inner = RenderInlineNodeContent(node).Trim();
                if (!string.IsNullOrEmpty(inner)) sb.Append($"''{inner}''");
                break;
            }
            case "u":
            {
                var inner = RenderInlineNodeContent(node).Trim();
                if (!string.IsNullOrEmpty(inner)) sb.Append($"<u>{inner}</u>");
                break;
            }
            case "s":
            case "del":
            case "strike":
            {
                var inner = RenderInlineNodeContent(node).Trim();
                if (!string.IsNullOrEmpty(inner)) sb.Append($"<s>{inner}</s>");
                break;
            }
            case "code":
            {
                var inner = HtmlEntity.DeEntitize(node.InnerText);
                if (!string.IsNullOrEmpty(inner)) sb.Append($"<code>{inner}</code>");
                break;
            }
            case "pre":
            {
                EnsureBlankLine(sb);
                var code = HtmlEntity.DeEntitize(node.InnerText).Trim('\r', '\n');
                sb.AppendLine("<syntaxhighlight>");
                sb.AppendLine(code);
                sb.AppendLine("</syntaxhighlight>");
                break;
            }
            case "blockquote":
            {
                EnsureBlankLine(sb);
                var inner = RenderInlineNodeContent(node).Trim();
                sb.AppendLine($"<blockquote>{inner}</blockquote>");
                break;
            }
            case "a":
            {
                var href = node.GetAttributeValue("href", "").Trim();
                var label = RenderInlineNodeContent(node).Trim();
                if (string.IsNullOrEmpty(href))
                {
                    sb.Append(label);
                }
                else if (href.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                         href.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append(string.IsNullOrEmpty(label) || label == href ? $"[{href}]" : $"[{href} {label}]");
                }
                else if (href.StartsWith("/wiki/", StringComparison.OrdinalIgnoreCase))
                {
                    var page = Uri.UnescapeDataString(href["/wiki/".Length..]).Replace('_', ' ');
                    sb.Append(string.IsNullOrEmpty(label) || label.Equals(page, StringComparison.OrdinalIgnoreCase)
                        ? $"[[{page}]]"
                        : $"[[{page}|{label}]]");
                }
                else
                {
                    sb.Append(string.IsNullOrEmpty(label) ? href : $"[[{href}|{label}]]");
                }
                break;
            }
            case "img":
            {
                var src = node.GetAttributeValue("src", "").Trim();
                var alt = node.GetAttributeValue("alt", "").Trim();
                var fileName = string.IsNullOrEmpty(src) ? "Image.png" : Path.GetFileName(src.Split('?')[0]);
                sb.Append(string.IsNullOrEmpty(alt) ? $"[[File:{fileName}|thumb]]" : $"[[File:{fileName}|thumb|{alt}]]");
                break;
            }
            case "ul":
            case "ol":
            {
                EnsureNewLine(sb);
                var marker = tag == "ul" ? '*' : '#';
                var nextPrefix = listPrefix + marker;
                foreach (var li in node.ChildNodes.Where(n => n.Name.Equals("li", StringComparison.OrdinalIgnoreCase)))
                {
                    var itemSb = new StringBuilder();
                    var nestedLists = new List<HtmlNode>();
                    foreach (var child in li.ChildNodes)
                    {
                        if (child.Name.Equals("ul", StringComparison.OrdinalIgnoreCase) ||
                            child.Name.Equals("ol", StringComparison.OrdinalIgnoreCase))
                        {
                            nestedLists.Add(child);
                        }
                        else
                        {
                            ConvertNode(child, itemSb, nextPrefix);
                        }
                    }
                    sb.AppendLine($"{nextPrefix} {itemSb.ToString().Trim()}");
                    foreach (var nested in nestedLists)
                    {
                        ConvertNode(nested, sb, nextPrefix);
                    }
                }
                if (string.IsNullOrEmpty(listPrefix)) sb.AppendLine();
                break;
            }
            case "table":
            {
                EnsureBlankLine(sb);
                sb.AppendLine(ConvertHtmlTableNode(node));
                sb.AppendLine();
                break;
            }
            default:
                ConvertChildren(node, sb, listPrefix);
                break;
        }
    }

    private static string ConvertHtmlTableNode(HtmlNode tableNode)
    {
        var sb = new StringBuilder();
        sb.AppendLine("{| class=\"wikitable\"");

        var cap = tableNode.SelectSingleNode("./caption");
        if (cap is not null)
        {
            var capText = RenderInlineNodeContent(cap).Trim();
            if (!string.IsNullOrEmpty(capText))
            {
                sb.AppendLine($"|+ {capText}");
            }
        }

        var rows = tableNode.SelectNodes(".//tr");
        if (rows is not null)
        {
            var first = true;
            foreach (var tr in rows)
            {
                var cells = tr.SelectNodes("./th|./td");
                if (cells is null || cells.Count == 0) continue;

                if (!first) sb.AppendLine("|-");
                first = false;

                var allTh = cells.All(c => c.Name.Equals("th", StringComparison.OrdinalIgnoreCase));
                var hasSpan = cells.Any(c => c.GetAttributeValue("colspan", 1) > 1 || c.GetAttributeValue("rowspan", 1) > 1);

                if (!hasSpan)
                {
                    var lead = allTh ? "!" : "|";
                    var sep = allTh ? " !! " : " || ";
                    var rendered = cells.Select(c =>
                    {
                        var val = RenderInlineNodeContent(c).Replace("\r\n", "<br />").Replace("\n", "<br />").Trim();
                        return string.IsNullOrEmpty(val) ? " " : val;
                    });
                    sb.AppendLine($"{lead} {string.Join(sep, rendered)}");
                }
                else
                {
                    foreach (var c in cells)
                    {
                        var isTh = c.Name.Equals("th", StringComparison.OrdinalIgnoreCase);
                        var lead = isTh ? "!" : "|";
                        var attrs = new List<string>();
                        var colspan = c.GetAttributeValue("colspan", 1);
                        var rowspan = c.GetAttributeValue("rowspan", 1);
                        if (colspan > 1) attrs.Add($"colspan=\"{colspan}\"");
                        if (rowspan > 1) attrs.Add($"rowspan=\"{rowspan}\"");
                        var val = RenderInlineNodeContent(c).Replace("\n", "<br />").Trim();
                        sb.AppendLine(attrs.Count > 0
                            ? $"{lead} {string.Join(' ', attrs)} | {val}"
                            : $"{lead} {val}");
                    }
                }
            }
        }

        sb.Append("|}");
        return sb.ToString();
    }

    private static string RenderInlineNodeContent(HtmlNode node)
    {
        var sb = new StringBuilder();
        ConvertChildren(node, sb, string.Empty);
        return sb.ToString();
    }

    private static void EnsureNewLine(StringBuilder sb)
    {
        if (sb.Length > 0 && sb[^1] != '\n')
        {
            sb.Append('\n');
        }
    }

    private static void EnsureBlankLine(StringBuilder sb)
    {
        if (sb.Length == 0) return;
        if (sb[^1] != '\n') sb.Append("\n\n");
        else if (sb.Length >= 2 && sb[^2] != '\n') sb.Append('\n');
    }
}
