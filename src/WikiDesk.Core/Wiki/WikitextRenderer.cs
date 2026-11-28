using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace WikiDesk.Core.Wiki;

public sealed class WikitextRenderOptions
{
    public bool DarkMode { get; set; }
    public string? LocalBaseDirectory { get; set; }
    public string ArticleTitle { get; set; } = string.Empty;
    public string TocTitle { get; set; } = "Contents";
}

public static class WikitextRenderer
{
    public static string RenderFullHtmlDocument(string wikitext, WikitextRenderOptions? options = null)
    {
        options ??= new WikitextRenderOptions();
        var bodyHtml = RenderBodyHtml(wikitext, options);
        return WrapWithVectorShell(bodyHtml, options);
    }

    public static string WrapWithVectorShell(string innerHtml, WikitextRenderOptions? options = null)
    {
        options ??= new WikitextRenderOptions();
        var bg = options.DarkMode ? "#181a1f" : "#ffffff";
        var fg = options.DarkMode ? "#e6e8ee" : "#202122";
        var subtleBg = options.DarkMode ? "#22262e" : "#f8f9fa";
        var headerBg = options.DarkMode ? "#2b303b" : "#eaecf0";
        var border = options.DarkMode ? "#3b4252" : "#a2a9b1";
        var link = options.DarkMode ? "#6cb6ff" : "#3366cc";
        var codeBg = options.DarkMode ? "#111318" : "#f6f8fa";
        var quoteBorder = options.DarkMode ? "#4c566a" : "#c8ccd1";

        return $$"""
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<style>
  :root {
    --bg: {{bg}};
    --fg: {{fg}};
    --subtle-bg: {{subtleBg}};
    --header-bg: {{headerBg}};
    --border: {{border}};
    --link: {{link}};
    --code-bg: {{codeBg}};
    --quote-border: {{quoteBorder}};
  }
  * { box-sizing: border-box; }
  body {
    margin: 0;
    padding: 22px 28px 48px 28px;
    background: var(--bg);
    color: var(--fg);
    font-family: -apple-system, "Segoe UI", "Microsoft YaHei UI", "Yu Gothic UI", "Meiryo", sans-serif;
    font-size: 15px;
    line-height: 1.65;
    overflow-wrap: anywhere;
  }
  .mw-page-title {
    font-family: "Linux Libertine", "Georgia", "Times New Roman", "Microsoft YaHei UI", "Yu Mincho", serif;
    font-size: 1.85em;
    font-weight: 400;
    border-bottom: 1px solid var(--border);
    padding-bottom: 4px;
    margin: 0 0 16px 0;
  }
  h1, h2, h3, h4, h5, h6 {
    color: var(--fg);
    margin: 1.2em 0 0.45em 0;
    line-height: 1.3;
  }
  h1, h2 {
    font-family: "Linux Libertine", "Georgia", "Microsoft YaHei UI", "Yu Gothic UI", serif;
    font-weight: 500;
    border-bottom: 1px solid var(--border);
    padding-bottom: 3px;
  }
  h2 { font-size: 1.45em; }
  h3 { font-size: 1.2em; font-weight: 600; }
  h4 { font-size: 1.06em; font-weight: 600; }
  p { margin: 0.55em 0 0.85em 0; }
  a { color: var(--link); text-decoration: none; }
  a:hover { text-decoration: underline; }
  a.external::after { content: " ↗"; font-size: 0.82em; opacity: 0.8; }

  /* TOC */
  .toc {
    display: table;
    background: var(--subtle-bg);
    border: 1px solid var(--border);
    padding: 10px 16px;
    margin: 12px 0 18px 0;
    border-radius: 3px;
    font-size: 0.93em;
  }
  .toc-title { font-weight: 700; text-align: center; margin-bottom: 6px; }
  .toc ul { list-style: none; padding-left: 0; margin: 0; }
  .toc ul ul { padding-left: 18px; }
  .toc li { margin: 3px 0; }

  /* Infobox */
  .infobox {
    float: right;
    clear: right;
    width: 280px;
    margin: 0 0 16px 20px;
    background: var(--subtle-bg);
    border: 1px solid var(--border);
    border-collapse: collapse;
    font-size: 0.9em;
    line-height: 1.45;
  }
  .infobox-title {
    background: var(--header-bg);
    font-weight: 700;
    font-size: 1.08em;
    text-align: center;
    padding: 7px 10px;
    border-bottom: 1px solid var(--border);
  }
  .infobox th {
    text-align: left;
    vertical-align: top;
    padding: 5px 8px;
    width: 38%;
    font-weight: 600;
    border-top: 1px solid var(--border);
  }
  .infobox td {
    vertical-align: top;
    padding: 5px 8px;
    border-top: 1px solid var(--border);
  }

  /* Wikitables */
  table.wikitable {
    background: var(--subtle-bg);
    color: var(--fg);
    margin: 1em 0;
    border: 1px solid var(--border);
    border-collapse: collapse;
    font-size: 0.95em;
  }
  table.wikitable > caption {
    font-weight: 700;
    padding: 5px;
  }
  table.wikitable th, table.wikitable td {
    border: 1px solid var(--border);
    padding: 6px 10px;
  }
  table.wikitable th {
    background: var(--header-bg);
    text-align: center;
    font-weight: 600;
  }
  table.wikitable.sortable th {
    cursor: pointer;
    user-select: none;
  }
  table.wikitable.sortable th::after {
    content: " ⇅";
    font-size: 0.8em;
    opacity: 0.6;
  }

  /* Thumbs & Media */
  .thumb {
    border: 1px solid var(--border);
    background: var(--subtle-bg);
    padding: 6px;
    margin: 6px 0 12px 16px;
    float: right;
    clear: right;
    max-width: 260px;
    font-size: 0.88em;
  }
  .thumb.tleft { float: left; clear: left; margin: 6px 16px 12px 0; }
  .thumb img { max-width: 100%; height: auto; display: block; margin: 0 auto; }
  .thumb-placeholder {
    padding: 22px 12px;
    text-align: center;
    background: var(--code-bg);
    border: 1px dashed var(--border);
    color: var(--link);
    font-weight: 600;
  }
  .thumbcaption { padding: 5px 3px 2px 3px; opacity: 0.92; }

  /* Code & Pre */
  pre, .mw-code {
    background: var(--code-bg);
    border: 1px solid var(--border);
    border-radius: 3px;
    padding: 10px 14px;
    overflow-x: auto;
    font-family: "Cascadia Mono", "Consolas", monospace;
    font-size: 0.9em;
    line-height: 1.5;
  }
  code {
    background: var(--code-bg);
    border: 1px solid var(--border);
    border-radius: 3px;
    padding: 1px 5px;
    font-family: "Cascadia Mono", "Consolas", monospace;
    font-size: 0.9em;
  }
  pre code { border: none; padding: 0; background: transparent; }

  blockquote {
    margin: 0.8em 0;
    padding: 6px 16px;
    border-left: 4px solid var(--quote-border);
    background: var(--subtle-bg);
  }
  .ambox {
    border: 1px solid var(--border);
    border-left: 6px solid #3366cc;
    background: var(--subtle-bg);
    padding: 10px 14px;
    margin: 12px 0;
  }
  .tpl-chip {
    display: inline-block;
    background: var(--subtle-bg);
    border: 1px dashed var(--border);
    border-radius: 3px;
    padding: 0 6px;
    font-family: "Consolas", monospace;
    font-size: 0.88em;
  }
  .redirect-box {
    padding: 10px 14px;
    background: var(--subtle-bg);
    border: 1px solid var(--border);
    font-size: 1.1em;
    margin-bottom: 14px;
  }
  ol.references {
    font-size: 0.9em;
    padding-left: 24px;
    border-top: 1px dashed var(--border);
    padding-top: 8px;
  }
  .catlinks {
    clear: both;
    margin-top: 28px;
    padding: 8px 12px;
    background: var(--subtle-bg);
    border: 1px solid var(--border);
    font-size: 0.9em;
  }
  hr { border: 0; border-top: 1px solid var(--border); margin: 16px 0; }
  dt { font-weight: 700; margin-top: 6px; }
  dd { margin-left: 24px; }
</style>
</head>
<body>
{{(string.IsNullOrWhiteSpace(options.ArticleTitle) ? "" : $"<h1 class=\"mw-page-title\">{WebUtility.HtmlEncode(options.ArticleTitle)}</h1>")}}
<div class="mw-parser-output">
{{innerHtml}}
</div>
<script>
  document.addEventListener('click', function(e) {
    const th = e.target.closest('table.sortable th');
    if (th) {
      const table = th.closest('table');
      const idx = Array.from(th.parentNode.children).indexOf(th);
      const rows = Array.from(table.querySelectorAll('tr')).slice(1);
      const asc = th.dataset.asc !== '1';
      th.dataset.asc = asc ? '1' : '0';
      rows.sort((a, b) => {
        const av = (a.children[idx]?.innerText || '').trim();
        const bv = (b.children[idx]?.innerText || '').trim();
        const an = parseFloat(av), bn = parseFloat(bv);
        if (!isNaN(an) && !isNaN(bn)) return asc ? an - bn : bn - an;
        return asc ? av.localeCompare(bv) : bv.localeCompare(av);
      });
      rows.forEach(r => table.tBodies[0] ? table.tBodies[0].appendChild(r) : table.appendChild(r));
    }
  });
  window.scrollToRatio = function(ratio) {
    const max = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
    window.scrollTo({ top: max * ratio, behavior: 'auto' });
  };
  window.scrollToAnchor = function(id) {
    const el = document.getElementById(id);
    if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
  };
</script>
</body>
</html>
""";
    }

    public static string RenderBodyHtml(string wikitext, WikitextRenderOptions? options = null)
    {
        options ??= new WikitextRenderOptions();
        if (string.IsNullOrWhiteSpace(wikitext))
        {
            return string.Empty;
        }

        var text = wikitext.Replace("\r\n", "\n");
        var tokens = new List<string>();
        string MakeToken(string html)
        {
            var id = $"\u0001WTKN_{tokens.Count}_\u0002";
            tokens.Add(html);
            return id;
        }

        // 1. Strip HTML comments
        text = Regex.Replace(text, @"<!--[\s\S]*?-->", string.Empty);

        // 2. Magic flags
        var noToc = text.Contains("__NOTOC__", StringComparison.OrdinalIgnoreCase);
        var forceToc = text.Contains("__TOC__", StringComparison.OrdinalIgnoreCase) ||
                       text.Contains("__FORCETOC__", StringComparison.OrdinalIgnoreCase);
        text = Regex.Replace(text, @"__(?:NOTOC|FORCETOC|NOEDITSECTION|HIDDENCAT)__", string.Empty, RegexOptions.IgnoreCase);

        // 3. Protect verbatim blocks: <nowiki>, <syntaxhighlight>/<source>, <pre>
        text = Regex.Replace(text, @"<nowiki>([\s\S]*?)</nowiki>", m =>
            MakeToken(WebUtility.HtmlEncode(m.Groups[1].Value)), RegexOptions.IgnoreCase);

        text = Regex.Replace(text, @"<(?:syntaxhighlight|source)(?:\s+[^>]*)?>([\s\S]*?)</(?:syntaxhighlight|source)>", m =>
        {
            var code = m.Groups[1].Value.Trim('\r', '\n');
            return MakeToken($"<pre class=\"mw-code\"><code>{WebUtility.HtmlEncode(code)}</code></pre>");
        }, RegexOptions.IgnoreCase);

        text = Regex.Replace(text, @"<pre(?:\s+[^>]*)?>([\s\S]*?)</pre>", m =>
        {
            var code = m.Groups[1].Value.Trim('\r', '\n');
            return MakeToken($"<pre>{WebUtility.HtmlEncode(code)}</pre>");
        }, RegexOptions.IgnoreCase);

        // 4. Redirect handling
        var redirectMatch = Regex.Match(text, @"^\s*#(?:REDIRECT|重定向|転送)\s*\[\[([^\]]+)\]\]", RegexOptions.IgnoreCase);
        if (redirectMatch.Success)
        {
            var target = WebUtility.HtmlEncode(redirectMatch.Groups[1].Value);
            return $"<div class=\"redirect-box\">↳ REDIRECT <a href=\"#{target}\">{target}</a></div>";
        }

        // 5. Extract Categories
        var categories = new List<string>();
        text = Regex.Replace(text, @"\[\[\s*(?:Category|分类|カテゴリ)\s*:\s*([^|\]]+)(?:\|[^\]]*)?\]\]", m =>
        {
            categories.Add(m.Groups[1].Value.Trim());
            return string.Empty;
        }, RegexOptions.IgnoreCase);

        // 6. Collect <ref> footnotes
        var footnotes = new List<string>();
        text = Regex.Replace(text, @"<ref(?:\s+[^>/]*)?>([\s\S]*?)</ref>", m =>
        {
            footnotes.Add(m.Groups[1].Value.Trim());
            var n = footnotes.Count;
            return MakeToken($"<sup id=\"cite_ref-{n}\"><a href=\"#cite_note-{n}\">[{n}]</a></sup>");
        }, RegexOptions.IgnoreCase);

        // 7. Render multi-line / inline Templates {{...}}
        text = RenderTemplates(text, MakeToken, footnotes, options);

        // 8. Render <references />
        text = Regex.Replace(text, @"<references\s*/?>", _ => MakeToken(BuildReferencesHtml(footnotes, options)), RegexOptions.IgnoreCase);

        // 9. Render MediaWiki Tables {| ... |}
        text = RenderTables(text, MakeToken, options);

        // 10. Block & line-by-line parsing (Headings, Lists, Paragraphs, Blockquotes)
        var headings = new List<(int Level, string Title, string Id)>();
        var lines = text.Split('\n');
        var bodySb = new StringBuilder();
        var listStack = new Stack<char>(); // '*', '#', ':'
        var paragraphLines = new List<string>();

        void FlushParagraph()
        {
            if (paragraphLines.Count == 0) return;
            var joined = string.Join(" ", paragraphLines).Trim();
            paragraphLines.Clear();
            if (string.IsNullOrEmpty(joined)) return;
            if (joined.StartsWith("\u0001WTKN_") && joined.EndsWith("_\u0002") && joined.Count(c => c == '\u0001') == 1)
            {
                bodySb.AppendLine(joined);
            }
            else
            {
                bodySb.AppendLine($"<p>{FormatInline(joined, options)}</p>");
            }
        }

        void CloseListsTo(int targetDepth, string prefix = "")
        {
            while (listStack.Count > targetDepth)
            {
                var ch = listStack.Pop();
                bodySb.AppendLine(ch switch { '*' => "</ul>", '#' => "</ol>", ':' => "</dl>", _ => "" });
            }
        }

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd('\r');

            if (string.IsNullOrWhiteSpace(line))
            {
                FlushParagraph();
                CloseListsTo(0);
                continue;
            }

            if (line.Trim() == "__TOC__")
            {
                FlushParagraph();
                CloseListsTo(0);
                bodySb.AppendLine("<!--TOC_PLACEHOLDER-->");
                continue;
            }

            if (Regex.IsMatch(line, @"^-{4,}\s*$"))
            {
                FlushParagraph();
                CloseListsTo(0);
                bodySb.AppendLine("<hr />");
                continue;
            }

            // Headings
            var hMatch = Regex.Match(line, @"^(={1,6})\s*(.+?)\s*\1\s*$");
            if (hMatch.Success)
            {
                FlushParagraph();
                CloseListsTo(0);
                var lvl = hMatch.Groups[1].Length;
                var rawTitle = hMatch.Groups[2].Value.Trim();
                var plainTitle = OutlineExtractor.StripInlineMarkup(RestoreTokensPlain(rawTitle, tokens));
                var id = OutlineExtractor.MakeAnchorId(plainTitle, headings.Count);
                headings.Add((lvl, plainTitle, id));
                bodySb.AppendLine($"<h{lvl} id=\"{WebUtility.HtmlEncode(id)}\">{FormatInline(rawTitle, options)}</h{lvl}>");
                continue;
            }

            // Definition list '; term : def'
            if (line.StartsWith(';'))
            {
                FlushParagraph();
                CloseListsTo(0);
                var rest = line[1..];
                var colonIdx = rest.IndexOf(':');
                if (colonIdx >= 0)
                {
                    var dt = FormatInline(rest[..colonIdx].Trim(), options);
                    var dd = FormatInline(rest[(colonIdx + 1)..].Trim(), options);
                    bodySb.AppendLine($"<dl><dt>{dt}</dt><dd>{dd}</dd></dl>");
                }
                else
                {
                    bodySb.AppendLine($"<dl><dt>{FormatInline(rest.Trim(), options)}</dt></dl>");
                }
                continue;
            }

            // Bullet / Numbered / Indented lists
            var listMatch = Regex.Match(line, @"^([*#:]+)\s*(.*)$");
            if (listMatch.Success)
            {
                FlushParagraph();
                var markers = listMatch.Groups[1].Value;
                var itemContent = FormatInline(listMatch.Groups[2].Value, options);

                // Match common prefix with current stack
                var current = listStack.Reverse().ToArray();
                var common = 0;
                while (common < current.Length && common < markers.Length && current[common] == markers[common])
                {
                    common++;
                }

                CloseListsTo(common);
                for (var i = common; i < markers.Length; i++)
                {
                    var ch = markers[i];
                    listStack.Push(ch);
                    bodySb.AppendLine(ch switch { '*' => "<ul>", '#' => "<ol>", ':' => "<dl>", _ => "<ul>" });
                }

                var leaf = markers[^1];
                bodySb.AppendLine(leaf == ':' ? $"<dd>{itemContent}</dd>" : $"<li>{itemContent}</li>");
                continue;
            }

            // Leading-space preformatted line
            if (line.StartsWith(' ') && !line.TrimStart().StartsWith("\u0001WTKN_"))
            {
                FlushParagraph();
                CloseListsTo(0);
                bodySb.AppendLine($"<pre>{WebUtility.HtmlEncode(line[1..])}</pre>");
                continue;
            }

            CloseListsTo(0);
            paragraphLines.Add(line.Trim());
        }

        FlushParagraph();
        CloseListsTo(0);

        var finalHtml = bodySb.ToString();

        // Insert TOC if appropriate
        if (!noToc && (forceToc || headings.Count >= 3))
        {
            var tocHtml = BuildTocHtml(headings, options.TocTitle);
            if (finalHtml.Contains("<!--TOC_PLACEHOLDER-->"))
            {
                finalHtml = finalHtml.Replace("<!--TOC_PLACEHOLDER-->", tocHtml);
            }
            else
            {
                var firstH = Regex.Match(finalHtml, @"<h[1-6]\b");
                if (firstH.Success)
                {
                    finalHtml = finalHtml.Insert(firstH.Index, tocHtml + "\n");
                }
                else
                {
                    finalHtml = tocHtml + "\n" + finalHtml;
                }
            }
        }
        else
        {
            finalHtml = finalHtml.Replace("<!--TOC_PLACEHOLDER-->", string.Empty);
        }

        // Auto-append footnotes if user used <ref> without <references />
        if (footnotes.Count > 0 && !finalHtml.Contains("class=\"references\"") && !tokens.Any(t => t.Contains("class=\"references\"")))
        {
            finalHtml += "\n" + BuildReferencesHtml(footnotes, options);
        }

        // Categories footer
        if (categories.Count > 0)
        {
            var catLinks = string.Join(" · ", categories.Select(c => $"<a href=\"#cat:{WebUtility.HtmlEncode(c)}\">{WebUtility.HtmlEncode(c)}</a>"));
            finalHtml += $"\n<div class=\"catlinks\"><strong>Categories:</strong> {catLinks}</div>";
        }

        // Restore protected tokens (multiple passes for nested tokens)
        for (var pass = 0; pass < 4 && finalHtml.Contains("\u0001WTKN_"); pass++)
        {
            finalHtml = Regex.Replace(finalHtml, "\u0001WTKN_(\\d+)_\u0002", m =>
            {
                var idx = int.Parse(m.Groups[1].Value);
                return idx >= 0 && idx < tokens.Count ? tokens[idx] : string.Empty;
            });
        }

        return finalHtml;
    }

    private static string RestoreTokensPlain(string input, List<string> tokens)
    {
        return Regex.Replace(input, "\u0001WTKN_(\\d+)_\u0002", m =>
        {
            var idx = int.Parse(m.Groups[1].Value);
            return idx >= 0 && idx < tokens.Count ? Regex.Replace(tokens[idx], "<.*?>", string.Empty) : string.Empty;
        });
    }

    private static string RenderTemplates(string text, Func<string, string> makeToken, List<string> footnotes, WikitextRenderOptions options)
    {
        var sb = new StringBuilder();
        var i = 0;
        while (i < text.Length)
        {
            if (i + 1 < text.Length && text[i] == '{' && text[i + 1] == '{' && (i + 2 >= text.Length || text[i + 2] != '{'))
            {
                var depth = 0;
                var end = -1;
                for (var j = i; j < text.Length - 1; j++)
                {
                    if (text[j] == '{' && text[j + 1] == '{') { depth++; j++; }
                    else if (text[j] == '}' && text[j + 1] == '}')
                    {
                        depth--;
                        if (depth == 0) { end = j + 2; break; }
                        j++;
                    }
                }

                if (end > i)
                {
                    var rawTpl = text.Substring(i, end - i);
                    var model = TemplateParser.ParseTemplateCall(rawTpl);
                    var lowerName = model.TemplateName.ToLowerInvariant();

                    if (lowerName.StartsWith("infobox") || lowerName.Contains("信息框") || lowerName.Contains("基礎情報"))
                    {
                        sb.Append(makeToken(RenderInfoboxHtml(model, options)));
                    }
                    else if (lowerName is "reflist" or "references")
                    {
                        sb.Append(makeToken(BuildReferencesHtml(footnotes, options)));
                    }
                    else if (lowerName is "quote" or "blockquote" or "cquote")
                    {
                        var qText = model.Parameters.FirstOrDefault(p => p.Name is "text" or "1")?.Value ?? "";
                        var sign = model.Parameters.FirstOrDefault(p => p.Name is "sign" or "author" or "2")?.Value;
                        var citeHtml = string.IsNullOrWhiteSpace(sign) ? "" : $"<div>— <em>{FormatInline(sign, options)}</em></div>";
                        sb.Append(makeToken($"<blockquote>{FormatInline(qText, options)}{citeHtml}</blockquote>"));
                    }
                    else if (lowerName is "ambox" or "notice" or "note")
                    {
                        var msg = model.Parameters.FirstOrDefault(p => p.Name is "text" or "1")?.Value ?? model.TemplateName;
                        sb.Append(makeToken($"<div class=\"ambox\">{FormatInline(msg, options)}</div>"));
                    }
                    else if (lowerName.StartsWith("cite "))
                    {
                        var title = model.Parameters.FirstOrDefault(p => p.Name == "title")?.Value ?? "Citation";
                        var url = model.Parameters.FirstOrDefault(p => p.Name == "url")?.Value;
                        var pub = model.Parameters.FirstOrDefault(p => p.Name is "website" or "publisher")?.Value;
                        var linkHtml = string.IsNullOrWhiteSpace(url)
                            ? $"\"{WebUtility.HtmlEncode(title)}\""
                            : $"<a class=\"external\" href=\"{WebUtility.HtmlEncode(url)}\">\"{WebUtility.HtmlEncode(title)}\"</a>";
                        var pubHtml = string.IsNullOrWhiteSpace(pub) ? "" : $" <em>{WebUtility.HtmlEncode(pub)}</em>.";
                        sb.Append(makeToken($"<span class=\"citation\">{linkHtml}.{pubHtml}</span>"));
                    }
                    else
                    {
                        sb.Append(makeToken($"<span class=\"tpl-chip\">{{{{{WebUtility.HtmlEncode(model.TemplateName)}}}}}</span>"));
                    }

                    i = end;
                    continue;
                }
            }

            sb.Append(text[i]);
            i++;
        }

        return sb.ToString();
    }

    private static string RenderInfoboxHtml(TemplateCallModel model, WikitextRenderOptions options)
    {
        var sb = new StringBuilder();
        var boxTitle = model.Parameters.FirstOrDefault(p => p.Name.Equals("name", StringComparison.OrdinalIgnoreCase) ||
                                                            p.Name.Equals("title", StringComparison.OrdinalIgnoreCase))?.Value;
        if (string.IsNullOrWhiteSpace(boxTitle))
        {
            boxTitle = model.TemplateName;
        }

        sb.AppendLine("<table class=\"infobox\">");
        sb.AppendLine($"<tr><td colspan=\"2\" class=\"infobox-title\">{FormatInline(boxTitle, options)}</td></tr>");

        foreach (var p in model.Parameters)
        {
            if (string.IsNullOrWhiteSpace(p.Value)) continue;
            var keyLower = p.Name.ToLowerInvariant();
            if (keyLower is "name" or "title") continue;

            if (keyLower == "image")
            {
                sb.AppendLine($"<tr><td colspan=\"2\" style=\"text-align:center;\">{RenderFileEmbed(p.Value, options, inlineThumb: false)}</td></tr>");
                continue;
            }
            if (keyLower == "caption")
            {
                sb.AppendLine($"<tr><td colspan=\"2\" style=\"text-align:center;font-size:0.9em;\">{FormatInline(p.Value, options)}</td></tr>");
                continue;
            }
            if (keyLower.StartsWith("label") && int.TryParse(keyLower["label".Length..], out var n))
            {
                var dataVal = model.Parameters.FirstOrDefault(x => x.Name.Equals($"data{n}", StringComparison.OrdinalIgnoreCase))?.Value;
                if (!string.IsNullOrWhiteSpace(dataVal))
                {
                    sb.AppendLine($"<tr><th>{FormatInline(p.Value, options)}</th><td>{FormatInline(dataVal, options)}</td></tr>");
                }
                continue;
            }
            if (keyLower.StartsWith("data") && int.TryParse(keyLower["data".Length..], out _))
            {
                continue;
            }

            var displayLabel = p.Name.Replace('_', ' ');
            if (displayLabel.Length > 0)
            {
                displayLabel = char.ToUpperInvariant(displayLabel[0]) + displayLabel[1..];
            }
            sb.AppendLine($"<tr><th>{WebUtility.HtmlEncode(displayLabel)}</th><td>{FormatInline(p.Value, options)}</td></tr>");
        }

        sb.AppendLine("</table>");
        return sb.ToString();
    }

    private static string RenderTables(string text, Func<string, string> makeToken, WikitextRenderOptions options)
    {
        var sb = new StringBuilder();
        var i = 0;
        while (i < text.Length)
        {
            if (i + 1 < text.Length && text[i] == '{' && text[i + 1] == '|')
            {
                if (WikiTableModel.TryFindTableAtOffset(text, i + 1, out var start, out var len, out var tableModel) && start == i)
                {
                    sb.Append(makeToken(RenderWikiTableHtml(tableModel, options)));
                    i = start + len;
                    continue;
                }
            }
            sb.Append(text[i]);
            i++;
        }
        return sb.ToString();
    }

    private static string RenderWikiTableHtml(WikiTableModel model, WikitextRenderOptions options)
    {
        var classes = new List<string> { "wikitable" };
        if (model.Sortable) classes.Add("sortable");
        var sb = new StringBuilder();
        sb.AppendLine($"<table class=\"{string.Join(' ', classes)}\">");
        if (!string.IsNullOrWhiteSpace(model.Caption))
        {
            sb.AppendLine($"<caption>{FormatInline(model.Caption, options)}</caption>");
        }
        sb.AppendLine("<tbody>");

        for (var r = 0; r < model.Rows.Count; r++)
        {
            sb.Append("<tr>");
            var isHeader = model.HasHeaderRow && r == 0;
            var tag = isHeader ? "th" : "td";
            var row = model.Rows[r];

            for (var c = 0; c < row.Count; c++)
            {
                var align = c < model.ColumnAlignments.Count ? model.ColumnAlignments[c] : TableColAlign.Auto;
                var styleAttr = align switch
                {
                    TableColAlign.Left => " style=\"text-align:left;\"",
                    TableColAlign.Center => " style=\"text-align:center;\"",
                    TableColAlign.Right => " style=\"text-align:right;\"",
                    _ => ""
                };
                sb.Append($"<{tag}{styleAttr}>{FormatInline(row[c], options)}</{tag}>");
            }

            sb.AppendLine("</tr>");
        }

        sb.AppendLine("</tbody></table>");
        return sb.ToString();
    }

    private static string BuildTocHtml(List<(int Level, string Title, string Id)> headings, string tocTitle)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"<div id=\"toc\" class=\"toc\"><div class=\"toc-title\">{WebUtility.HtmlEncode(tocTitle)}</div><ul>");
        var minLvl = headings.Min(h => h.Level);
        var counters = new int[7];

        foreach (var h in headings)
        {
            var rel = Math.Max(0, h.Level - minLvl);
            counters[rel]++;
            for (var k = rel + 1; k < counters.Length; k++) counters[k] = 0;
            var numStr = string.Join('.', counters.Take(rel + 1).Where(n => n > 0));
            var indent = rel * 16;
            sb.AppendLine($"<li style=\"padding-left:{indent}px\"><a href=\"#{WebUtility.HtmlEncode(h.Id)}\">{numStr} {WebUtility.HtmlEncode(h.Title)}</a></li>");
        }

        sb.AppendLine("</ul></div>");
        return sb.ToString();
    }

    private static string BuildReferencesHtml(List<string> footnotes, WikitextRenderOptions options)
    {
        if (footnotes.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        sb.AppendLine("<ol class=\"references\">");
        for (var i = 0; i < footnotes.Count; i++)
        {
            var n = i + 1;
            sb.AppendLine($"<li id=\"cite_note-{n}\"><a href=\"#cite_ref-{n}\">↑</a> {FormatInline(footnotes[i], options)}</li>");
        }
        sb.AppendLine("</ol>");
        return sb.ToString();
    }

    public static string FormatInline(string input, WikitextRenderOptions options)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var inlineTokens = new List<string>();
        string Protect(string html)
        {
            var key = $"\u0003ITKN_{inlineTokens.Count}_\u0004";
            inlineTokens.Add(html);
            return key;
        }

        var s = input;

        // Protect allowed inline HTML tags and inline backticks
        s = Regex.Replace(s, @"<code(?:\s+[^>]*)?>([\s\S]*?)</code>", m =>
            Protect($"<code>{WebUtility.HtmlEncode(m.Groups[1].Value)}</code>"), RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"`([^`]+)`", m =>
            Protect($"<code>{WebUtility.HtmlEncode(m.Groups[1].Value)}</code>"));

        // File / Image embeds [[File:...|...]]
        s = Regex.Replace(s, @"\[\[\s*(?:File|Image|文件|图像|ファイル|画像)\s*:\s*([^\]]+)\]\]", m =>
            Protect(RenderFileEmbed(m.Groups[1].Value, options, inlineThumb: true)), RegexOptions.IgnoreCase);

        // Internal Wiki Links [[Target|Label]] or [[Target]]
        s = Regex.Replace(s, @"\[\[([^|\]]+)(?:\|([^\]]*))?\]\]", m =>
        {
            var target = m.Groups[1].Value.Trim();
            var label = m.Groups[2].Success && !string.IsNullOrEmpty(m.Groups[2].Value)
                ? m.Groups[2].Value
                : target;
            return Protect($"<a href=\"#wiki:{WebUtility.HtmlEncode(target)}\" title=\"{WebUtility.HtmlEncode(target)}\">{WebUtility.HtmlEncode(label)}</a>");
        });

        // External Links [https://example.com Label]
        s = Regex.Replace(s, @"\[(https?://[^\s\]]+)(?:\s+([^\]]+))?\]", m =>
        {
            var url = m.Groups[1].Value.Trim();
            var label = m.Groups[2].Success ? m.Groups[2].Value.Trim() : url;
            return Protect($"<a class=\"external\" href=\"{WebUtility.HtmlEncode(url)}\">{WebUtility.HtmlEncode(label)}</a>");
        });

        // Encode raw text except safe inline formatting tags (keep apostrophes literal for '''bold''' / ''italic'')
        s = WebUtility.HtmlEncode(s).Replace("&#39;", "'");

        // Restore safe inline HTML tags (<u>, <s>, <del>, <sub>, <sup>, <br>, <blockquote>)
        s = Regex.Replace(s, @"&lt;(/?(?:u|s|del|sub|sup|small|mark|blockquote))&gt;", "<$1>", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"&lt;br\s*/?&gt;", "<br />", RegexOptions.IgnoreCase);

        // Bold & Italic '''''both''''', '''bold''', ''italic''
        s = Regex.Replace(s, @"'''''(.+?)'''''", "<strong><em>$1</em></strong>");
        s = Regex.Replace(s, @"'''(.+?)'''", "<strong>$1</strong>");
        s = Regex.Replace(s, @"''(.+?)''", "<em>$1</em>");

        // Bare URLs
        s = Regex.Replace(s, @"(?<![""'=])(https?://[^\s<]+)", "<a class=\"external\" href=\"$1\">$1</a>");

        // Restore inline tokens
        s = Regex.Replace(s, "\u0003ITKN_(\\d+)_\u0004", m =>
        {
            var idx = int.Parse(m.Groups[1].Value);
            return idx >= 0 && idx < inlineTokens.Count ? inlineTokens[idx] : string.Empty;
        });

        return s;
    }

    private static string RenderFileEmbed(string spec, WikitextRenderOptions options, bool inlineThumb)
    {
        var parts = spec.Split('|').Select(p => p.Trim()).ToList();
        var fileName = parts.Count > 0 ? parts[0] : "Image";
        var isLeft = parts.Any(p => p.Equals("left", StringComparison.OrdinalIgnoreCase));
        var caption = parts.Count > 1
            ? parts.LastOrDefault(p => !p.Equals("thumb", StringComparison.OrdinalIgnoreCase) &&
                                       !p.Equals("thumbnail", StringComparison.OrdinalIgnoreCase) &&
                                       !p.Equals("frame", StringComparison.OrdinalIgnoreCase) &&
                                       !p.Equals("right", StringComparison.OrdinalIgnoreCase) &&
                                       !p.Equals("left", StringComparison.OrdinalIgnoreCase) &&
                                       !p.Equals("center", StringComparison.OrdinalIgnoreCase) &&
                                       !Regex.IsMatch(p, @"^\d*x?\d+px$", RegexOptions.IgnoreCase))
            : null;

        string imgContent;
        if (!string.IsNullOrEmpty(options.LocalBaseDirectory))
        {
            var candidate = Path.Combine(options.LocalBaseDirectory, fileName);
            if (File.Exists(candidate))
            {
                var fileUri = new Uri(candidate).AbsoluteUri;
                imgContent = $"<img src=\"{WebUtility.HtmlEncode(fileUri)}\" alt=\"{WebUtility.HtmlEncode(fileName)}\" />";
            }
            else
            {
                imgContent = $"<div class=\"thumb-placeholder\">🖼 {WebUtility.HtmlEncode(fileName)}</div>";
            }
        }
        else
        {
            imgContent = $"<div class=\"thumb-placeholder\">🖼 {WebUtility.HtmlEncode(fileName)}</div>";
        }

        if (!inlineThumb)
        {
            return imgContent;
        }

        var sideClass = isLeft ? " tleft" : "";
        var capHtml = string.IsNullOrWhiteSpace(caption) ? "" : $"<div class=\"thumbcaption\">{WebUtility.HtmlEncode(caption)}</div>";
        return $"<div class=\"thumb{sideClass}\">{imgContent}{capHtml}</div>";
    }
}
