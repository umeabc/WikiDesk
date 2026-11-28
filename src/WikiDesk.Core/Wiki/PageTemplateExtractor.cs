using System.Text;
using System.Text.RegularExpressions;

namespace WikiDesk.Core.Wiki;

public sealed record ExtractedTemplateUsage(
    string TemplateName,
    string RawCall,
    int LineNumber,
    int StartOffset,
    int Length,
    int NestingDepth,
    TemplateCallModel Model)
{
    public int ParameterCount => Model.Parameters.Count;

    public string SummaryDisplay =>
        ParameterCount > 0
            ? $"{{{{{TemplateName}}}}} ({ParameterCount}p · Ln {LineNumber})"
            : $"{{{{{TemplateName}}}}} (Ln {LineNumber})";
}

public sealed record UniqueTemplateSummary(
    string TemplateName,
    int UsageCount,
    int FirstLineNumber,
    IReadOnlyList<string> DistinctParameterNames,
    TemplateCallModel SampleModel)
{
    public string DisplayLabel => UsageCount > 1
        ? $"{{{{{TemplateName}}}}} ×{UsageCount}"
        : $"{{{{{TemplateName}}}}}";
}

public static class PageTemplateExtractor
{
    private static readonly HashSet<string> MagicWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "!", "=", "PAGENAME", "PAGENAMEE", "FULLPAGENAME", "FULLPAGENAMEE",
        "BASEPAGENAME", "SUBPAGENAME", "TALKPAGENAME", "SUBJECTPAGENAME",
        "NAMESPACE", "NAMESPACENUMBER", "SITENAME", "SERVER", "SERVERNAME",
        "SCRIPTPATH", "CURRENTYEAR", "CURRENTMONTH", "CURRENTMONTHNAME",
        "CURRENTDAY", "CURRENTDAY2", "CURRENTDOW", "CURRENTTIME", "CURRENTTIMESTAMP",
        "LOCALYEAR", "LOCALMONTH", "LOCALDAY", "NUMBEROFPAGES", "NUMBEROFARTICLES",
        "NUMBEROFUSERS", "REVISIONID", "REVISIONUSER", "CONTENTLANGUAGE"
    };

    private static readonly string[] MagicPrefixes =
    [
        "DEFAULTSORT:", "DISPLAYTITLE:", "PROTECTIONLEVEL:", "PAGESIZE:",
        "ns:", "urlencode:", "anchorencode:", "lc:", "uc:", "lcfirst:", "ucfirst:",
        "formatnum:", "padleft:", "padright:", "plural:", "grammar:", "gender:", "int:"
    ];

    public static IReadOnlyList<ExtractedTemplateUsage> ExtractTemplateCalls(string? wikitext, bool includeParserFunctions = false)
    {
        if (string.IsNullOrEmpty(wikitext))
        {
            return [];
        }

        // Mask comments and verbatim tags with spaces so offsets and newlines remain 100% identical
        var masked = MaskNonParsedRegions(wikitext);
        var lineStarts = ComputeLineStartOffsets(wikitext);
        var stack = new Stack<(int Index, int BraceCount)>();
        var rawMatches = new List<(int Start, int Length, int Depth)>();

        var i = 0;
        while (i < masked.Length)
        {
            if (i + 2 < masked.Length && masked[i] == '{' && masked[i + 1] == '{' && masked[i + 2] == '{')
            {
                stack.Push((i, 3));
                i += 3;
                continue;
            }

            if (i + 1 < masked.Length && masked[i] == '{' && masked[i + 1] == '{')
            {
                stack.Push((i, 2));
                i += 2;
                continue;
            }

            if (i + 2 < masked.Length && masked[i] == '}' && masked[i + 1] == '}' && masked[i + 2] == '}')
            {
                if (stack.Count > 0 && stack.Peek().BraceCount == 3)
                {
                    stack.Pop();
                    i += 3;
                    continue;
                }

                if (stack.Count > 0 && stack.Peek().BraceCount == 2)
                {
                    var open = stack.Pop();
                    var depth = stack.Count(s => s.BraceCount == 2);
                    rawMatches.Add((open.Index, (i + 2) - open.Index, depth));
                    i += 2;
                    continue;
                }
            }

            if (i + 1 < masked.Length && masked[i] == '}' && masked[i + 1] == '}')
            {
                if (stack.Count > 0)
                {
                    var open = stack.Pop();
                    if (open.BraceCount == 2)
                    {
                        var depth = stack.Count(s => s.BraceCount == 2);
                        rawMatches.Add((open.Index, (i + 2) - open.Index, depth));
                    }
                    i += 2;
                    continue;
                }
            }

            i++;
        }

        rawMatches.Sort((a, b) => a.Start.CompareTo(b.Start));
        var results = new List<ExtractedTemplateUsage>(rawMatches.Count);

        foreach (var m in rawMatches)
        {
            var rawSlice = wikitext.Substring(m.Start, m.Length);
            var parsedModel = TemplateParser.ParseTemplateCall(rawSlice);
            var rawName = parsedModel.TemplateName.Trim();
            if (string.IsNullOrEmpty(rawName))
            {
                continue;
            }

            if (!includeParserFunctions && IsMagicOrParserFunction(rawName))
            {
                continue;
            }

            var cleanName = NormalizeTemplateName(rawName);
            parsedModel.TemplateName = cleanName;
            var lineNum = GetLineNumberForOffset(lineStarts, m.Start);

            results.Add(new ExtractedTemplateUsage(
                cleanName,
                rawSlice,
                lineNum,
                m.Start,
                m.Length,
                m.Depth,
                parsedModel));
        }

        return results;
    }

    public static IReadOnlyList<UniqueTemplateSummary> SummarizeUniqueTemplates(IReadOnlyList<ExtractedTemplateUsage> usages)
    {
        return usages
            .GroupBy(u => NormalizeKey(u.TemplateName))
            .Select(g =>
            {
                var first = g.OrderBy(x => x.StartOffset).First();
                var distinctParams = g
                    .SelectMany(x => x.Model.Parameters.Select(p => p.Name.Trim()))
                    .Where(n => !string.IsNullOrEmpty(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                // Build merged sample model containing all observed parameter keys
                var mergedModel = new TemplateCallModel
                {
                    TemplateName = first.TemplateName,
                    BlockFormat = distinctParams.Count >= 3 || first.Model.BlockFormat,
                    AlignEquals = true
                };

                foreach (var pName in distinctParams)
                {
                    var sampleVal = first.Model.Parameters
                        .FirstOrDefault(p => p.Name.Equals(pName, StringComparison.OrdinalIgnoreCase))?.Value ?? string.Empty;
                    mergedModel.Parameters.Add(new TemplateParamItem
                    {
                        Name = pName,
                        Value = sampleVal
                    });
                }

                return new UniqueTemplateSummary(
                    first.TemplateName,
                    g.Count(),
                    first.LineNumber,
                    distinctParams,
                    mergedModel);
            })
            .OrderByDescending(s => s.UsageCount)
            .ThenBy(s => s.TemplateName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Extracts parameter definitions ({{{paramName}}} or {{{paramName|default}}}) from the wikitext of a Template:... page itself.
    /// </summary>
    public static List<TemplateParamItem> ExtractTemplateDefinitionParams(string? templateSourceWikitext)
    {
        if (string.IsNullOrWhiteSpace(templateSourceWikitext))
        {
            return [];
        }

        // Remove <noinclude>...</noinclude> documentation blocks so doc examples don't pollute actual template parameters
        var activeSource = Regex.Replace(templateSourceWikitext, @"<noinclude>[\s\S]*?</noinclude>", string.Empty, RegexOptions.IgnoreCase);
        activeSource = MaskNonParsedRegions(activeSource);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<TemplateParamItem>();

        var stack = new Stack<(int Index, int BraceCount)>();
        var rawTripleSpans = new List<(int InnerStart, int InnerLength)>();

        var i = 0;
        while (i < activeSource.Length)
        {
            if (i + 2 < activeSource.Length && activeSource[i] == '{' && activeSource[i + 1] == '{' && activeSource[i + 2] == '{')
            {
                stack.Push((i + 3, 3));
                i += 3;
                continue;
            }

            if (i + 1 < activeSource.Length && activeSource[i] == '{' && activeSource[i + 1] == '{')
            {
                stack.Push((i + 2, 2));
                i += 2;
                continue;
            }

            if (i + 2 < activeSource.Length && activeSource[i] == '}' && activeSource[i + 1] == '}' && activeSource[i + 2] == '}')
            {
                if (stack.Count > 0 && stack.Peek().BraceCount == 3)
                {
                    var open = stack.Pop();
                    rawTripleSpans.Add((open.Index, i - open.Index));
                    i += 3;
                    continue;
                }

                if (stack.Count > 0 && stack.Peek().BraceCount == 2)
                {
                    stack.Pop();
                    i += 2;
                    continue;
                }
            }

            if (i + 1 < activeSource.Length && activeSource[i] == '}' && activeSource[i + 1] == '}')
            {
                if (stack.Count > 0)
                {
                    stack.Pop();
                    i += 2;
                    continue;
                }
            }

            i++;
        }

        rawTripleSpans.Sort((a, b) => a.InnerStart.CompareTo(b.InnerStart));

        foreach (var (innerStart, innerLen) in rawTripleSpans)
        {
            var inner = activeSource.Substring(innerStart, innerLen);
            var pipeIdx = FindTopLevelPipe(inner);
            var paramName = (pipeIdx >= 0 ? inner[..pipeIdx] : inner).Trim();
            if (string.IsNullOrEmpty(paramName) ||
                paramName.Contains('\n') ||
                paramName.Contains('<') ||
                paramName.Contains('{') ||
                !seen.Add(paramName))
            {
                continue;
            }

            var defaultVal = pipeIdx >= 0 ? inner[(pipeIdx + 1)..].Trim() : string.Empty;
            if (defaultVal.StartsWith("{{") || defaultVal.Contains('\n'))
            {
                // Keep default value clean when it's complex parser logic
                defaultVal = string.Empty;
            }

            list.Add(new TemplateParamItem
            {
                Name = paramName,
                Value = defaultVal,
                Hint = string.IsNullOrEmpty(defaultVal) ? "From template source" : $"Default: {defaultVal}"
            });
        }

        return list;
    }

    private static int FindTopLevelPipe(string text)
    {
        var braceDepth = 0;
        var bracketDepth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '{') braceDepth++;
            else if (text[i] == '}' && braceDepth > 0) braceDepth--;
            else if (text[i] == '[') bracketDepth++;
            else if (text[i] == ']' && bracketDepth > 0) bracketDepth--;
            else if (text[i] == '|' && braceDepth == 0 && bracketDepth == 0) return i;
        }
        return -1;
    }

    public static string NormalizeTemplateName(string rawName)
    {
        var s = rawName.Trim();
        // Remove HTML comments if any were inline inside the template name line
        s = Regex.Replace(s, @"<!--[\s\S]*?-->", string.Empty).Trim();

        string[] prefixes = ["Template:", "模板:", "テンプレート:", "msg:", "raw:"];
        foreach (var prefix in prefixes)
        {
            if (s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                s = s[prefix.Length..].Trim();
                break;
            }
        }

        s = s.Replace('_', ' ');
        if (s.Length > 0)
        {
            s = char.ToUpperInvariant(s[0]) + s[1..];
        }

        return s;
    }

    public static string ToFullTemplatePageTitle(string templateName)
    {
        var trimmed = templateName.Trim();
        if (trimmed.StartsWith("Template:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("Module:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains(':'))
        {
            return trimmed;
        }

        return $"Template:{NormalizeTemplateName(trimmed)}";
    }

    private static string NormalizeKey(string name) =>
        NormalizeTemplateName(name).ToLowerInvariant();

    public static bool IsMagicOrParserFunction(string rawName)
    {
        var trimmed = rawName.Trim();
        if (trimmed.StartsWith('#') || trimmed.StartsWith("subst:", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (MagicWords.Contains(trimmed))
        {
            return true;
        }

        return MagicPrefixes.Any(p => trimmed.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    private static string MaskNonParsedRegions(string text)
    {
        var chars = text.ToCharArray();

        void BlankRange(int start, int length)
        {
            for (var k = start; k < start + length && k < chars.Length; k++)
            {
                if (chars[k] != '\n' && chars[k] != '\r')
                {
                    chars[k] = ' ';
                }
            }
        }

        string[] patterns =
        [
            @"<!--[\s\S]*?-->",
            @"<nowiki>[\s\S]*?</nowiki>",
            @"<(?:syntaxhighlight|source)(?:\s+[^>]*)?>[\s\S]*?</(?:syntaxhighlight|source)>",
            @"<pre(?:\s+[^>]*)?>[\s\S]*?</pre>"
        ];

        foreach (var pat in patterns)
        {
            foreach (Match m in Regex.Matches(text, pat, RegexOptions.IgnoreCase))
            {
                BlankRange(m.Index, m.Length);
            }
        }

        return new string(chars);
    }

    private static List<int> ComputeLineStartOffsets(string text)
    {
        var starts = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                starts.Add(i + 1);
            }
        }
        return starts;
    }

    private static int GetLineNumberForOffset(List<int> lineStarts, int offset)
    {
        var idx = lineStarts.BinarySearch(offset);
        return idx >= 0 ? idx + 1 : (~idx);
    }
}
