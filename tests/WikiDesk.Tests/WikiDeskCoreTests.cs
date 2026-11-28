using System.IO.Compression;
using System.Net;
using System.Text;
using WikiDesk.Core.Config;
using WikiDesk.Core.Converters;
using WikiDesk.Core.I18n;
using WikiDesk.Core.MediaWikiApi;
using WikiDesk.Core.Wiki;

namespace WikiDesk.Tests;

public class WikiDeskCoreTests
{
    [Fact]
    public void I18n_AllThreeLanguages_HaveExactKeyParityAndNonEmptyStrings()
    {
        var enKeys = Translations.En.Keys.OrderBy(k => k).ToList();
        var zhKeys = Translations.ZhCn.Keys.OrderBy(k => k).ToList();
        var jaKeys = Translations.Ja.Keys.OrderBy(k => k).ToList();

        var missingInZh = enKeys.Except(zhKeys).ToList();
        var missingInJa = enKeys.Except(jaKeys).ToList();
        var extraInZh = zhKeys.Except(enKeys).ToList();
        var extraInJa = jaKeys.Except(enKeys).ToList();

        Assert.Empty(missingInZh);
        Assert.Empty(missingInJa);
        Assert.Empty(extraInZh);
        Assert.Empty(extraInJa);

        foreach (var key in enKeys)
        {
            Assert.False(string.IsNullOrWhiteSpace(Translations.En[key]), $"EN key '{key}' is empty");
            Assert.False(string.IsNullOrWhiteSpace(Translations.ZhCn[key]), $"ZH-CN key '{key}' is empty");
            Assert.False(string.IsNullOrWhiteSpace(Translations.Ja[key]), $"JA key '{key}' is empty");
        }
    }

    [Theory]
    [InlineData("en", AppLanguage.En)]
    [InlineData("zh-cn", AppLanguage.ZhCn)]
    [InlineData("zh_CN", AppLanguage.ZhCn)]
    [InlineData("jp", AppLanguage.Ja)]
    [InlineData("ja-JP", AppLanguage.Ja)]
    public void AppLanguage_FromCode_ParsesExpectedLanguage(string input, AppLanguage expected)
    {
        Assert.Equal(expected, AppLanguageExtensions.FromCode(input));
    }

    [Fact]
    public void LocalizationService_SwitchingLanguage_NotifiesIndexerChange()
    {
        var svc = new LocalizationService { CurrentLanguage = AppLanguage.En };
        var notifiedProps = new List<string>();
        svc.PropertyChanged += (_, e) => { if (e.PropertyName is not null) notifiedProps.Add(e.PropertyName); };

        svc.CurrentLanguage = AppLanguage.Ja;
        Assert.Contains("Item[]", notifiedProps);
        Assert.Equal("準備完了", svc["Ready"]);

        svc.CurrentLanguage = AppLanguage.ZhCn;
        Assert.Equal("就绪", svc["Ready"]);
    }

    [Fact]
    public void WikitextRenderer_RendersHeadingsTablesInfoboxRefsAndCategories()
    {
        var wiki = """
{{Infobox software
| name = WikiDesk
| operating_system = Windows
}}
'''WikiDesk''' supports [[MediaWiki|wiki syntax]]<ref>First note</ref>.

== Section One ==
* Item A
* Item B

== Section Two ==
{| class="wikitable sortable"
! Name !! Score
|-
| Alpha || 100
|}

== Section Three ==
<nowiki>[[NotALink]]</nowiki>

== References ==
<references />
[[Category:Editors]]
""";

        var html = WikitextRenderer.RenderFullHtmlDocument(wiki, new WikitextRenderOptions { DarkMode = true });

        Assert.Contains("class=\"infobox\"", html);
        Assert.Contains("<strong>WikiDesk</strong>", html);
        Assert.Contains("wiki syntax</a>", html);
        Assert.Contains("id=\"toc\"", html);
        Assert.Contains("class=\"wikitable sortable\"", html);
        Assert.Contains("[[NotALink]]", html);
        Assert.Contains("id=\"cite_note-1\"", html);
        Assert.Contains("Editors</a>", html);
    }

    [Fact]
    public void WikiTableModel_FindsTableAtCursor_AndRoundTripsCleanly()
    {
        var doc = """
Intro paragraph.

{| class="wikitable sortable"
|+ Sample Caption
! Feature !! Status
|-
| Visual Grid || [[Ready|Done]]
|-
| API Sync || Active
|}

Closing paragraph.
""";
        var caretInside = doc.IndexOf("Visual Grid", StringComparison.Ordinal);
        var found = WikiTableModel.TryFindTableAtOffset(doc, caretInside, out var start, out var len, out var model);

        Assert.True(found);
        Assert.Equal("Sample Caption", model.Caption);
        Assert.True(model.Sortable);
        Assert.True(model.HasHeaderRow);
        Assert.Equal(3, model.RowCount);
        Assert.Equal(2, model.ColumnCount);
        Assert.Equal("[[Ready|Done]]", model.Rows[1][1]);
        Assert.StartsWith("{|", doc.Substring(start, len));
        Assert.EndsWith("|}", doc.Substring(start, len));

        var regenerated = model.ToWikitext();
        Assert.Contains("|+ Sample Caption", regenerated);
        Assert.Contains("! Feature !! Status", regenerated);
    }

    [Fact]
    public void WikiTableModel_ParsesExcelTsvAndCsvWithQuotes()
    {
        var tsv = "Product\tPrice\tNotes\nKeyboard\t$99\tMechanical\nMouse\t$49\tWireless";
        var tsvModel = WikiTableModel.FromDelimitedText(tsv);
        Assert.Equal(3, tsvModel.RowCount);
        Assert.Equal("$99", tsvModel.Rows[1][1]);

        var csv = "City,Population,Note\nTokyo,\"14,000,000\",\"Capital, Japan\"";
        var csvModel = WikiTableModel.FromDelimitedText(csv, ',');
        Assert.Equal(2, csvModel.RowCount);
        Assert.Equal("14,000,000", csvModel.Rows[1][1]);
        Assert.Equal("Capital, Japan", csvModel.Rows[1][2]);
    }

    [Fact]
    public void TemplateParser_FindsTemplateWithNestedLinks_AndFormatsInfobox()
    {
        var text = "Lead text {{Infobox game | title = Beatmania | genre = [[Rhythm game|Music]] | year = 1997}} tail.";
        var caret = text.IndexOf("Beatmania", StringComparison.Ordinal);

        var ok = TemplateParser.TryFindTemplateAtOffset(text, caret, out _, out _, out var tpl);
        Assert.True(ok);
        Assert.Equal("Infobox game", tpl.TemplateName);
        Assert.Equal(3, tpl.Parameters.Count);
        Assert.Equal("[[Rhythm game|Music]]", tpl.Parameters[1].Value);

        tpl.BlockFormat = true;
        tpl.AlignEquals = true;
        var formatted = tpl.ToWikitext();
        Assert.Contains("| title = Beatmania", formatted);
        Assert.Contains("| genre = [[Rhythm game|Music]]", formatted);
    }

    [Fact]
    public void MarkdownConverter_ConvertsHeadingsLinksCodeAndTables()
    {
        var md = """
## Overview
Visit [MediaWiki](https://www.mediawiki.org) for **bold** and *italic* docs.

| Col1 | Col2 |
| :--- | ---: |
| A | 10 |

```python
print(1)
```
""";
        var wiki = MarkdownToWikiConverter.Convert(md);
        Assert.Contains("== Overview ==", wiki);
        Assert.Contains("[https://www.mediawiki.org MediaWiki]", wiki);
        Assert.Contains("'''bold'''", wiki);
        Assert.Contains("''italic''", wiki);
        Assert.Contains("{| class=\"wikitable\"", wiki);
        Assert.Contains("text-align:right;", wiki);
        Assert.Contains("<syntaxhighlight lang=\"python\">", wiki);
    }

    [Fact]
    public void HtmlConverter_StripsCfHtmlHeader_AndConvertsRichTable()
    {
        var cfHtml = """
Version:0.9
StartHTML:00000090
<!--StartFragment-->
<h2>Report</h2>
<p>See <b>important</b> <a href="/wiki/Help:Tables">table guide</a>.</p>
<table>
  <tr><th>Key</th><th>Value</th></tr>
  <tr><td>OS</td><td>Windows</td></tr>
</table>
<!--EndFragment-->
""";
        var wiki = HtmlToWikiConverter.Convert(cfHtml);
        Assert.Contains("== Report ==", wiki);
        Assert.Contains("'''important'''", wiki);
        Assert.Contains("[[Help:Tables|table guide]]", wiki);
        Assert.Contains("! Key !! Value", wiki);
        Assert.Contains("| OS || Windows", wiki);
    }

    [Fact]
    public void DocxConverter_ReadsOpenXmlHeadingsFormattingHyperlinksAndTables()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var relsEntry = zip.CreateEntry("word/_rels/document.xml.rels");
            using (var sw = new StreamWriter(relsEntry.Open(), Encoding.UTF8))
            {
                sw.Write("""
<?xml version="1.0" encoding="utf-8"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink" Target="https://example.org/docs" TargetMode="External"/>
</Relationships>
""");
            }

            var docEntry = zip.CreateEntry("word/document.xml");
            using (var sw = new StreamWriter(docEntry.Open(), Encoding.UTF8))
            {
                sw.Write("""
<?xml version="1.0" encoding="utf-8"?>
<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
            xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
  <w:body>
    <w:p>
      <w:pPr><w:pStyle w:val="Heading2"/></w:pPr>
      <w:r><w:t>Architecture</w:t></w:r>
    </w:p>
    <w:p>
      <w:r><w:rPr><w:b/></w:rPr><w:t>Native</w:t></w:r>
      <w:r><w:t> editor — </w:t></w:r>
      <w:hyperlink r:id="rId1"><w:r><w:t>Read Docs</w:t></w:r></w:hyperlink>
    </w:p>
    <w:tbl>
      <w:tr>
        <w:tc><w:p><w:r><w:t>Item</w:t></w:r></w:p></w:tc>
        <w:tc><w:p><w:r><w:t>Qty</w:t></w:r></w:p></w:tc>
      </w:tr>
      <w:tr>
        <w:tc><w:p><w:r><w:t>Widget</w:t></w:r></w:p></w:tc>
        <w:tc><w:p><w:r><w:t>5</w:t></w:r></w:p></w:tc>
      </w:tr>
    </w:tbl>
  </w:body>
</w:document>
""");
            }
        }

        ms.Position = 0;
        var wiki = DocxToWikiConverter.ConvertStream(ms);
        Assert.Contains("== Architecture ==", wiki);
        Assert.Contains("'''Native'''", wiki);
        Assert.Contains("[https://example.org/docs Read Docs]", wiki);
        Assert.Contains("! Item !! Qty", wiki);
        Assert.Contains("| Widget || 5", wiki);
    }

    [Fact]
    public async Task MediaWikiClient_NormalizesUrl_Authenticates_Fetches_AndPublishes()
    {
        Assert.Equal("https://en.wikipedia.org/w/api.php", MediaWikiClient.NormalizeInitialUrl("en.wikipedia.org/wiki/Main_Page"));

        var handler = new FakeMediaWikiHandler();
        using var client = new MediaWikiClient("https://wiki.example.test", handler);

        var site = await client.ConnectAndAuthenticateAsync("Admin@WikiDeskBot", "secret-bot-pass");
        Assert.Equal("TestWiki", site.SiteName);
        Assert.Equal("Admin", site.LoggedInUser);

        var page = await client.FetchPageAsync("Main Page");
        Assert.False(page.Missing);
        Assert.Equal(42, page.RevisionId);
        Assert.Contains("Hello Wiki", page.Content);

        var editRes = await client.PublishPageAsync("Main Page", "== Updated ==", "Updated via WikiDesk", minorEdit: true, baseTimestamp: page.BaseTimestamp);
        Assert.True(editRes.Success);
        Assert.Equal(43, editRes.NewRevisionId);
    }

    [Fact]
    public void DpapiHelper_ProtectsAndUnprotectsSecrets()
    {
        const string secret = "BotUser@MyBotPassword#2026!";
        var encrypted = DpapiHelper.Protect(secret);
        Assert.NotEqual(secret, encrypted);
        Assert.Equal(secret, DpapiHelper.Unprotect(encrypted));
    }

    [Fact]
    public void PageTemplateExtractor_ExtractsNestedTemplates_IgnoresVerbatimAndMagicWords()
    {
        var wiki = """
<!-- {{CommentedOut|a=1}} -->
{{DISPLAYTITLE:Custom Title}}
{{Infobox software
| name = WikiDesk
| website = {{URL|https://example.org}}
}}
Body with citation<ref>{{Cite web|url=https://a.test|title=A}}</ref> and second<ref>{{cite_web|url=https://b.test|title=B|author=Jane}}</ref>.
{{#if: 1 | yes | no }}
<nowiki>{{IgnoredInNowiki|x=y}}</nowiki>
{{PAGENAME}}
""";

        var usages = PageTemplateExtractor.ExtractTemplateCalls(wiki);
        Assert.Equal(4, usages.Count);
        Assert.Equal("Infobox software", usages[0].TemplateName);
        Assert.Equal(0, usages[0].NestingDepth);
        Assert.Equal("URL", usages[1].TemplateName);
        Assert.Equal(1, usages[1].NestingDepth);
        Assert.Equal("Cite web", usages[2].TemplateName);
        Assert.Equal("Cite web", usages[3].TemplateName);

        var unique = PageTemplateExtractor.SummarizeUniqueTemplates(usages);
        Assert.Equal(3, unique.Count);
        var citeSummary = unique.Single(u => u.TemplateName == "Cite web");
        Assert.Equal(2, citeSummary.UsageCount);
        Assert.Contains("author", citeSummary.DistinctParameterNames);
    }

    [Fact]
    public void PageTemplateExtractor_ExtractsTemplateDefinitionParams_ExcludingNoinclude()
    {
        var templateSource = """
<div class="box">
  <h3>{{{title|Default Heading}}}</h3>
  <p>{{{body}}}</p>
  <span>{{{1|{{FallbackBadge}}}}}</span>
</div><noinclude>
{{Documentation}}
Example: {{{doc_only_param|123}}}
</noinclude>
""";

        var defs = PageTemplateExtractor.ExtractTemplateDefinitionParams(templateSource);
        var names = defs.Select(d => d.Name).ToList();
        Assert.Equal(["title", "body", "1"], names);
        Assert.Equal("Default Heading", defs[0].Value);
        Assert.DoesNotContain("doc_only_param", names);
    }

    [Fact]
    public async Task MediaWikiClient_FetchesPageTemplatesWithContinuation_AndTemplateSchema()
    {
        var handler = new FakeMediaWikiHandler();
        using var client = new MediaWikiClient("https://wiki.example.test/w/api.php", handler);

        var templates = await client.FetchPageTemplatesAsync("Main Page");
        Assert.Equal(2, templates.Count);
        Assert.Contains(templates, t => t.CleanName == "Infobox software");
        Assert.Contains(templates, t => t.CleanName == "Cite web");

        var schema = await client.FetchTemplateSchemaAsync("Infobox software");
        Assert.True(schema.Exists);
        Assert.Equal("Template:Infobox software", schema.FullTitle);
        Assert.Equal("Standard software infobox", schema.Description);
        Assert.Contains(schema.Parameters, p => p.Name == "name" && p.Hint.Contains("[Required]"));
        Assert.Contains(schema.Parameters, p => p.Name == "license" && p.Value == "MIT");
    }

    private sealed class FakeMediaWikiHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var q = request.RequestUri?.Query ?? string.Empty;
            var body = request.Content is not null ? await request.Content.ReadAsStringAsync(cancellationToken) : string.Empty;

            string json;
            if (q.Contains("meta=siteinfo"))
            {
                json = """{"query":{"general":{"sitename":"TestWiki","generator":"MediaWiki 1.43","base":"https://wiki.example.test/wiki/Main_Page"}}}""";
            }
            else if (q.Contains("type=login"))
            {
                json = """{"query":{"tokens":{"logintoken":"lgtoken123+\\"}}}""";
            }
            else if (body.Contains("action=login"))
            {
                json = """{"login":{"result":"Success","lgusername":"Admin"}}""";
            }
            else if (q.Contains("prop=templates"))
            {
                if (!q.Contains("tlcontinue="))
                {
                    json = """{"continue":{"tlcontinue":"1|10|Cite_web"},"query":{"pages":[{"pageid":1,"title":"Main Page","templates":[{"ns":10,"title":"Template:Infobox software"}]}]}}""";
                }
                else
                {
                    json = """{"query":{"pages":[{"pageid":1,"title":"Main Page","templates":[{"ns":10,"title":"Template:Cite web"}]}]}}""";
                }
            }
            else if (q.Contains("action=templatedata"))
            {
                json = """{"pages":{"100":{"title":"Template:Infobox software","description":"Standard software infobox","params":{"name":{"description":"Program name","required":true}}}}}""";
            }
            else if (q.Contains("prop=revisions") && q.Contains("Infobox"))
            {
                json = """{"query":{"pages":[{"pageid":100,"title":"Template:Infobox software","revisions":[{"revid":99,"timestamp":"2026-11-28T12:00:00Z","slots":{"main":{"content":"<div>{{{name}}} - {{{license|MIT}}}</div>"}}}]}]}}""";
            }
            else if (q.Contains("prop=revisions"))
            {
                json = """{"query":{"pages":[{"pageid":1,"title":"Main Page","revisions":[{"revid":42,"timestamp":"2026-11-28T12:00:00Z","slots":{"main":{"content":"== Hello Wiki =="}}}]}]}}""";
            }
            else if (q.Contains("type=csrf"))
            {
                json = """{"query":{"tokens":{"csrftoken":"csrftoken456+\\"}}}""";
            }
            else if (body.Contains("action=edit"))
            {
                json = """{"edit":{"result":"Success","title":"Main Page","newrevid":43,"newtimestamp":"2026-11-28T12:05:00Z"}}""";
            }
            else
            {
                json = """{"query":{}}""";
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }
}
