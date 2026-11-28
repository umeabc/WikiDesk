using WikiDesk.Core.Wiki;

namespace WikiDesk.Core.Converters;

public static class SmartClipboardConverter
{
    public static string ConvertClipboardOrText(string? htmlData, string? plainText)
    {
        // 1. Prefer HTML clipboard if it has rich structures (tables, headings, links, formatting, lists)
        if (!string.IsNullOrWhiteSpace(htmlData))
        {
            var fragment = HtmlToWikiConverter.ExtractClipboardFragment(htmlData);
            if (ContainsRichHtmlMarkup(fragment))
            {
                var converted = HtmlToWikiConverter.Convert(fragment);
                if (!string.IsNullOrWhiteSpace(converted))
                {
                    return converted;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(plainText))
        {
            return string.Empty;
        }

        // 2. Detect Excel / spreadsheet tab-delimited grid (multiple columns with '\t')
        if (LooksLikeTabDelimitedTable(plainText))
        {
            return WikiTableModel.FromDelimitedText(plainText, '\t').ToWikitext();
        }

        // 3. Detect Markdown headings / links / GFM tables
        if (LooksLikeMarkdown(plainText))
        {
            return MarkdownToWikiConverter.Convert(plainText);
        }

        return plainText;
    }

    public static string ConvertFileAuto(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        return ext switch
        {
            ".docx" => DocxToWikiConverter.ConvertFile(filePath),
            ".md" or ".markdown" => MarkdownToWikiConverter.Convert(File.ReadAllText(filePath)),
            ".html" or ".htm" => HtmlToWikiConverter.Convert(File.ReadAllText(filePath)),
            ".csv" => WikiTableModel.FromDelimitedText(File.ReadAllText(filePath), ',').ToWikitext(),
            ".tsv" => WikiTableModel.FromDelimitedText(File.ReadAllText(filePath), '\t').ToWikitext(),
            _ => File.ReadAllText(filePath)
        };
    }

    private static bool ContainsRichHtmlMarkup(string html)
    {
        string[] markers = ["<table", "<h1", "<h2", "<h3", "<h4", "<ul", "<ol", "<a ", "<strong", "<b", "<em", "<i", "<blockquote", "<pre"];
        return markers.Any(m => html.Contains(m, StringComparison.OrdinalIgnoreCase));
    }

    private static bool LooksLikeTabDelimitedTable(string text)
    {
        var lines = text.Replace("\r\n", "\n").Trim().Split('\n');
        return lines.Length >= 1 && lines[0].Contains('\t') && lines.Count(l => l.Contains('\t')) >= Math.Min(2, lines.Length);
    }

    private static bool LooksLikeMarkdown(string text)
    {
        return text.Contains("```") ||
               text.Contains("](") ||
               text.StartsWith("# ") ||
               text.Contains("\n## ") ||
               text.Contains("**");
    }
}
