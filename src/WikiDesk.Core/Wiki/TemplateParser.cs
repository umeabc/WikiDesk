using System.Text;
using WikiDesk.Core.Config;

namespace WikiDesk.Core.Wiki;

public sealed class TemplateParamItem
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Hint { get; set; } = string.Empty;
}

public sealed class TemplateCallModel
{
    public string TemplateName { get; set; } = "Infobox";
    public bool BlockFormat { get; set; } = true;
    public bool AlignEquals { get; set; } = true;
    public List<TemplateParamItem> Parameters { get; set; } = [];

    public string ToWikitext()
    {
        var name = string.IsNullOrWhiteSpace(TemplateName) ? "Template" : TemplateName.Trim();
        var activeParams = Parameters
            .Where(p => !string.IsNullOrWhiteSpace(p.Name) || !string.IsNullOrWhiteSpace(p.Value))
            .ToList();

        if (!BlockFormat)
        {
            var sbInline = new StringBuilder();
            sbInline.Append("{{").Append(name);
            var positionalIndex = 1;
            foreach (var p in activeParams)
            {
                sbInline.Append('|');
                var pName = p.Name.Trim();
                if (string.IsNullOrEmpty(pName) || pName == positionalIndex.ToString())
                {
                    sbInline.Append(p.Value.Trim());
                    positionalIndex++;
                }
                else
                {
                    sbInline.Append(pName).Append('=').Append(p.Value.Trim());
                }
            }
            sbInline.Append("}}");
            return sbInline.ToString();
        }

        var sb = new StringBuilder();
        sb.AppendLine($"{{{{{name}");
        var maxNameLen = AlignEquals && activeParams.Count > 0
            ? activeParams.Max(p => p.Name.Trim().Length)
            : 0;

        foreach (var p in activeParams)
        {
            var pName = p.Name.Trim();
            var pVal = p.Value.Trim();
            if (string.IsNullOrEmpty(pName))
            {
                sb.AppendLine($"| {pVal}");
            }
            else if (AlignEquals && maxNameLen > 0)
            {
                sb.AppendLine($"| {pName.PadRight(maxNameLen)} = {pVal}");
            }
            else
            {
                sb.AppendLine($"| {pName} = {pVal}");
            }
        }

        sb.Append("}}");
        return sb.ToString();
    }
}

public static class TemplateParser
{
    public static bool TryFindTemplateAtOffset(string wikitext, int caretOffset, out int startOffset, out int length, out TemplateCallModel model)
    {
        startOffset = 0;
        length = 0;
        model = new TemplateCallModel();
        if (string.IsNullOrEmpty(wikitext))
        {
            return false;
        }

        var clamped = Math.Clamp(caretOffset, 0, wikitext.Length);
        var searchFrom = Math.Min(clamped, Math.Max(0, wikitext.Length - 1));

        // Walk backward to find enclosing '{{' that isn't closed before caret
        var openIdx = -1;
        var closeBalance = 0;
        for (var i = searchFrom; i >= 0; i--)
        {
            if (i + 1 < wikitext.Length && wikitext.AsSpan(i, 2).SequenceEqual("}}") && i + 2 <= clamped)
            {
                closeBalance++;
                i--;
                continue;
            }

            if (i + 1 < wikitext.Length && wikitext.AsSpan(i, 2).SequenceEqual("{{"))
            {
                if (i + 2 < wikitext.Length && wikitext[i + 2] == '{')
                {
                    continue; // Skip template triple-brace variable {{{x}}}
                }

                if (closeBalance > 0)
                {
                    closeBalance--;
                }
                else
                {
                    openIdx = i;
                    break;
                }
            }
        }

        if (openIdx < 0)
        {
            return false;
        }

        var depth = 0;
        var closeIdx = -1;
        for (var i = openIdx; i < wikitext.Length - 1; i++)
        {
            var two = wikitext.AsSpan(i, 2);
            if (two.SequenceEqual("{{"))
            {
                depth++;
                i++;
            }
            else if (two.SequenceEqual("}}"))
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
        model = ParseTemplateCall(wikitext.Substring(startOffset, length));
        return true;
    }

    public static TemplateCallModel ParseTemplateCall(string rawTemplate)
    {
        var trimmed = rawTemplate.Trim();
        if (trimmed.StartsWith("{{") && trimmed.EndsWith("}}") && trimmed.Length >= 4)
        {
            trimmed = trimmed[2..^2];
        }

        var isMultiline = rawTemplate.Contains('\n');
        var segments = SplitTopLevelPipes(trimmed);
        var model = new TemplateCallModel
        {
            TemplateName = segments.Count > 0 ? segments[0].Trim() : "Template",
            BlockFormat = isMultiline,
            AlignEquals = isMultiline
        };

        var positional = 1;
        for (var i = 1; i < segments.Count; i++)
        {
            var seg = segments[i];
            var eqIdx = FindTopLevelEquals(seg);
            if (eqIdx > 0)
            {
                var key = seg[..eqIdx].Trim();
                var val = seg[(eqIdx + 1)..].Trim();
                model.Parameters.Add(new TemplateParamItem { Name = key, Value = val });
            }
            else
            {
                model.Parameters.Add(new TemplateParamItem
                {
                    Name = positional.ToString(),
                    Value = seg.Trim(),
                    Hint = "Positional"
                });
                positional++;
            }
        }

        return model;
    }

    private static List<string> SplitTopLevelPipes(string inner)
    {
        var parts = new List<string>();
        var sb = new StringBuilder();
        var tplDepth = 0;
        var linkDepth = 0;

        for (var i = 0; i < inner.Length; i++)
        {
            if (i + 1 < inner.Length)
            {
                var two = inner.AsSpan(i, 2);
                if (two.SequenceEqual("{{")) { tplDepth++; sb.Append("{{"); i++; continue; }
                if (two.SequenceEqual("}}") && tplDepth > 0) { tplDepth--; sb.Append("}}"); i++; continue; }
                if (two.SequenceEqual("[[")) { linkDepth++; sb.Append("[["); i++; continue; }
                if (two.SequenceEqual("]]") && linkDepth > 0) { linkDepth--; sb.Append("]]"); i++; continue; }
            }

            if (inner[i] == '|' && tplDepth == 0 && linkDepth == 0)
            {
                parts.Add(sb.ToString());
                sb.Clear();
                continue;
            }

            sb.Append(inner[i]);
        }

        parts.Add(sb.ToString());
        return parts;
    }

    private static int FindTopLevelEquals(string segment)
    {
        var tplDepth = 0;
        var linkDepth = 0;
        for (var i = 0; i < segment.Length; i++)
        {
            if (i + 1 < segment.Length)
            {
                var two = segment.AsSpan(i, 2);
                if (two.SequenceEqual("{{")) { tplDepth++; i++; continue; }
                if (two.SequenceEqual("}}") && tplDepth > 0) { tplDepth--; i++; continue; }
                if (two.SequenceEqual("[[")) { linkDepth++; i++; continue; }
                if (two.SequenceEqual("]]") && linkDepth > 0) { linkDepth--; i++; continue; }
            }

            if (segment[i] == '=' && tplDepth == 0 && linkDepth == 0)
            {
                return i;
            }
        }

        return -1;
    }

    public static IReadOnlyList<TemplateCallModel> GetPresets() =>
    [
        new TemplateCallModel
        {
            TemplateName = "Infobox",
            BlockFormat = true,
            AlignEquals = true,
            Parameters =
            [
                new() { Name = "title", Value = "", Hint = "Box title" },
                new() { Name = "image", Value = "", Hint = "Example.png" },
                new() { Name = "caption", Value = "", Hint = "Image caption" },
                new() { Name = "label1", Value = "Category", Hint = "Row 1 label" },
                new() { Name = "data1", Value = "", Hint = "Row 1 value" },
                new() { Name = "label2", Value = "Website", Hint = "Row 2 label" },
                new() { Name = "data2", Value = "", Hint = "Row 2 value" }
            ]
        },
        new TemplateCallModel
        {
            TemplateName = "Infobox software",
            BlockFormat = true,
            AlignEquals = true,
            Parameters =
            [
                new() { Name = "name", Value = "", Hint = "Software name" },
                new() { Name = "developer", Value = "", Hint = "Author / Organization" },
                new() { Name = "latest_release_version", Value = "1.0.0", Hint = "Version" },
                new() { Name = "operating_system", Value = "Windows", Hint = "Supported OS" },
                new() { Name = "license", Value = "", Hint = "MIT / GPL / Proprietary" },
                new() { Name = "website", Value = "", Hint = "https://..." }
            ]
        },
        new TemplateCallModel
        {
            TemplateName = "Cite web",
            BlockFormat = false,
            AlignEquals = false,
            Parameters =
            [
                new() { Name = "url", Value = "https://example.com", Hint = "Source URL" },
                new() { Name = "title", Value = "", Hint = "Article title" },
                new() { Name = "website", Value = "", Hint = "Publisher / Website" },
                new() { Name = "date", Value = "", Hint = "YYYY-MM-DD" },
                new() { Name = "access-date", Value = DateTime.Now.ToString("yyyy-MM-dd"), Hint = "Retrieved date" }
            ]
        },
        new TemplateCallModel
        {
            TemplateName = "Cite book",
            BlockFormat = false,
            AlignEquals = false,
            Parameters =
            [
                new() { Name = "last", Value = "", Hint = "Author surname" },
                new() { Name = "first", Value = "", Hint = "Author given name" },
                new() { Name = "title", Value = "", Hint = "Book title" },
                new() { Name = "publisher", Value = "", Hint = "Publisher" },
                new() { Name = "year", Value = "", Hint = "Publication year" },
                new() { Name = "isbn", Value = "", Hint = "ISBN" }
            ]
        },
        new TemplateCallModel
        {
            TemplateName = "Quote",
            BlockFormat = false,
            AlignEquals = false,
            Parameters =
            [
                new() { Name = "text", Value = "", Hint = "Quoted passage" },
                new() { Name = "sign", Value = "", Hint = "Author" },
                new() { Name = "source", Value = "", Hint = "Work / Source" }
            ]
        }
    ];

    public static IReadOnlyList<WikiSnippet> GetBuiltInSnippets() =>
    [
        new WikiSnippet
        {
            Name = "Infobox (Standard)",
            Category = "Templates",
            IsBuiltIn = true,
            Content = """
{{Infobox
| title   = Article Title
| image   = Example.jpg
| caption = Caption text
| label1  = Type
| data1   = Value 1
| label2  = Status
| data2   = Active
}}
"""
        },
        new WikiSnippet
        {
            Name = "Wikitable (Sortable 3x3)",
            Category = "Tables",
            IsBuiltIn = true,
            Content = """
{| class="wikitable sortable"
|+ Table Caption
! Column A !! Column B !! Column C
|-
| Row 1A || Row 1B || Row 1C
|-
| Row 2A || Row 2B || Row 2C
|}
"""
        },
        new WikiSnippet
        {
            Name = "Footnote + Cite Web",
            Category = "References",
            IsBuiltIn = true,
            Content = "<ref>{{Cite web|url=https://example.org|title=Reference Title|access-date=2026-01-01}}</ref>"
        },
        new WikiSnippet
        {
            Name = "References Section",
            Category = "References",
            IsBuiltIn = true,
            Content = """
== References ==
<references />
"""
        },
        new WikiSnippet
        {
            Name = "Image Gallery",
            Category = "Media",
            IsBuiltIn = true,
            Content = """
<gallery mode="packed" heights="160">
File:Example1.jpg|First caption
File:Example2.jpg|Second caption
</gallery>
"""
        },
        new WikiSnippet
        {
            Name = "Notice / Ambox",
            Category = "Templates",
            IsBuiltIn = true,
            Content = """
{{Ambox
| type = notice
| text = '''Note:''' Important article notice or editorial banner.
}}
"""
        },
        new WikiSnippet
        {
            Name = "SyntaxHighlight Block",
            Category = "Code",
            IsBuiltIn = true,
            Content = """
<syntaxhighlight lang="python" line>
def hello_wiki():
    print("Hello, MediaWiki!")
</syntaxhighlight>
"""
        }
    ];
}
