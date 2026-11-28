using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using WikiDesk.Core.Wiki;

namespace WikiDesk.Core.MediaWikiApi;

public sealed class MediaWikiClient : IDisposable
{
    private readonly CookieContainer _cookies = new();
    private readonly HttpClient _http;

    public string ApiEndpoint { get; private set; }
    public string? LoggedInUsername { get; private set; }

    public MediaWikiClient(string siteOrApiUrl, HttpMessageHandler? customHandler = null)
    {
        ApiEndpoint = NormalizeInitialUrl(siteOrApiUrl);
        if (customHandler is not null)
        {
            _http = new HttpClient(customHandler, disposeHandler: false);
        }
        else
        {
            var handler = new HttpClientHandler
            {
                CookieContainer = _cookies,
                UseCookies = true,
                AutomaticDecompression = DecompressionMethods.All,
                AllowAutoRedirect = true
            };
            _http = new HttpClient(handler, disposeHandler: true);
        }

        _http.Timeout = TimeSpan.FromSeconds(25);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("WikiDesk/1.1 (Windows Native MediaWiki Desktop Editor)");
    }

    public static string NormalizeInitialUrl(string rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return string.Empty;
        }

        var trimmed = rawUrl.Trim();
        if (!trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = "https://" + trimmed;
        }

        if (trimmed.Contains("api.php", StringComparison.OrdinalIgnoreCase))
        {
            var idx = trimmed.IndexOf("api.php", StringComparison.OrdinalIgnoreCase);
            return trimmed[..(idx + "api.php".Length)];
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            return trimmed;
        }

        var authority = uri.GetLeftPart(UriPartial.Authority);
        var path = uri.AbsolutePath.TrimEnd('/');
        if (string.IsNullOrEmpty(path) || path.StartsWith("/wiki", StringComparison.OrdinalIgnoreCase))
        {
            return $"{authority}/w/api.php";
        }

        return $"{authority}{path}/api.php";
    }

    public static IReadOnlyList<string> BuildCandidateApiEndpoints(string rawUrl)
    {
        var list = new List<string>();
        var primary = NormalizeInitialUrl(rawUrl);
        if (!string.IsNullOrEmpty(primary))
        {
            list.Add(primary);
        }

        if (Uri.TryCreate(primary, UriKind.Absolute, out var uri))
        {
            var authority = uri.GetLeftPart(UriPartial.Authority);
            foreach (var candidate in new[] { $"{authority}/w/api.php", $"{authority}/api.php", $"{authority}/wiki/api.php" })
            {
                if (!list.Contains(candidate, StringComparer.OrdinalIgnoreCase))
                {
                    list.Add(candidate);
                }
            }
        }

        return list;
    }

    public async Task<WikiSiteInfo> ConnectAndAuthenticateAsync(string? username, string? password, CancellationToken ct = default)
    {
        Exception? lastError = null;
        string? workingEndpoint = null;
        JsonDocument? siteDoc = null;

        foreach (var candidate in BuildCandidateApiEndpoints(ApiEndpoint))
        {
            try
            {
                var queryUrl = $"{candidate}?action=query&meta=siteinfo&siprop=general&format=json&formatversion=2";
                using var resp = await _http.GetAsync(queryUrl, ct);
                resp.EnsureSuccessStatusCode();
                var text = await resp.Content.ReadAsStringAsync(ct);
                var doc = JsonDocument.Parse(text);
                if (doc.RootElement.TryGetProperty("query", out var q) && q.TryGetProperty("general", out _))
                {
                    workingEndpoint = candidate;
                    siteDoc = doc;
                    break;
                }
                doc.Dispose();
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }

        if (workingEndpoint is null || siteDoc is null)
        {
            throw new InvalidOperationException(
                $"Unable to reach MediaWiki api.php endpoint from '{ApiEndpoint}'. {lastError?.Message}");
        }

        ApiEndpoint = workingEndpoint;
        using (siteDoc)
        {
            var general = siteDoc.RootElement.GetProperty("query").GetProperty("general");
            var siteName = general.TryGetProperty("sitename", out var sn) ? sn.GetString() ?? "MediaWiki" : "MediaWiki";
            var generator = general.TryGetProperty("generator", out var gen) ? gen.GetString() ?? "MediaWiki" : "MediaWiki";
            var baseUrl = general.TryGetProperty("base", out var bs) ? bs.GetString() ?? workingEndpoint : workingEndpoint;

            if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
            {
                await LoginInternalAsync(username.Trim(), password, ct);
            }

            return new WikiSiteInfo(siteName, generator, baseUrl, ApiEndpoint, LoggedInUsername);
        }
    }

    private async Task LoginInternalAsync(string username, string password, CancellationToken ct)
    {
        var tokenUrl = $"{ApiEndpoint}?action=query&meta=tokens&type=login&format=json&formatversion=2";
        var tokenJson = await _http.GetStringAsync(tokenUrl, ct);
        using var tokenDoc = JsonDocument.Parse(tokenJson);
        var loginToken = tokenDoc.RootElement
            .GetProperty("query")
            .GetProperty("tokens")
            .GetProperty("logintoken")
            .GetString() ?? throw new InvalidOperationException("Server did not return a login token.");

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["action"] = "login",
            ["lgname"] = username,
            ["lgpassword"] = password,
            ["lgtoken"] = loginToken,
            ["format"] = "json",
            ["formatversion"] = "2"
        });

        using var resp = await _http.PostAsync(ApiEndpoint, form, ct);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(ct);
        using var loginDoc = JsonDocument.Parse(body);

        if (loginDoc.RootElement.TryGetProperty("error", out var err))
        {
            throw new InvalidOperationException(err.GetProperty("info").GetString() ?? "MediaWiki login error.");
        }

        var loginObj = loginDoc.RootElement.GetProperty("login");
        var result = loginObj.GetProperty("result").GetString();
        if (!string.Equals(result, "Success", StringComparison.OrdinalIgnoreCase))
        {
            var reason = loginObj.TryGetProperty("reason", out var r) ? r.GetString() : result;
            throw new InvalidOperationException($"Login failed ({result}): {reason}");
        }

        LoggedInUsername = loginObj.TryGetProperty("lgusername", out var lgu) ? lgu.GetString() : username;
    }

    public async Task<IReadOnlyList<WikiSearchHit>> SearchPagesAsync(string searchQuery, int limit = 20, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(searchQuery))
        {
            return [];
        }

        var url = $"{ApiEndpoint}?action=query&list=search&srsearch={Uri.EscapeDataString(searchQuery.Trim())}&srlimit={limit}&format=json&formatversion=2";
        var json = await _http.GetStringAsync(url, ct);
        using var doc = JsonDocument.Parse(json);

        var results = new List<WikiSearchHit>();
        if (doc.RootElement.TryGetProperty("query", out var q) &&
            q.TryGetProperty("search", out var arr) &&
            arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in arr.EnumerateArray())
            {
                var title = item.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                var rawSnippet = item.TryGetProperty("snippet", out var s) ? s.GetString() ?? "" : "";
                var cleanSnippet = WebUtility.HtmlDecode(Regex.Replace(rawSnippet, "<.*?>", string.Empty));
                var words = item.TryGetProperty("wordcount", out var wc) && wc.TryGetInt32(out var wcVal) ? wcVal : 0;
                var ts = item.TryGetProperty("timestamp", out var tsEl) ? tsEl.GetString() ?? "" : "";
                results.Add(new WikiSearchHit(title, cleanSnippet, words, ts));
            }
        }

        return results;
    }

    public async Task<WikiPageData> FetchPageAsync(string title, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Page title is required.", nameof(title));
        }

        var url = $"{ApiEndpoint}?action=query&prop=revisions&titles={Uri.EscapeDataString(title.Trim())}&rvprop=content|timestamp|ids&rvslots=main&format=json&formatversion=2";
        var json = await _http.GetStringAsync(url, ct);
        using var doc = JsonDocument.Parse(json);

        if (doc.RootElement.TryGetProperty("error", out var err))
        {
            throw new InvalidOperationException(err.GetProperty("info").GetString() ?? "Failed to fetch page.");
        }

        var pages = doc.RootElement.GetProperty("query").GetProperty("pages");
        var page = pages.EnumerateArray().FirstOrDefault();
        if (page.ValueKind == JsonValueKind.Undefined)
        {
            return new WikiPageData(title.Trim(), string.Empty, 0, null, Missing: true);
        }

        var canonicalTitle = page.TryGetProperty("title", out var tEl) ? tEl.GetString() ?? title.Trim() : title.Trim();
        var missing = page.TryGetProperty("missing", out var mEl) && mEl.ValueKind == JsonValueKind.True && mEl.GetBoolean();
        if (missing || !page.TryGetProperty("revisions", out var revs) || revs.GetArrayLength() == 0)
        {
            return new WikiPageData(canonicalTitle, string.Empty, 0, null, Missing: true);
        }

        var rev = revs[0];
        var revId = rev.TryGetProperty("revid", out var rId) ? rId.GetInt64() : 0;
        var timestamp = rev.TryGetProperty("timestamp", out var ts) ? ts.GetString() : null;
        var content = string.Empty;

        if (rev.TryGetProperty("slots", out var slots) &&
            slots.TryGetProperty("main", out var mainSlot) &&
            mainSlot.TryGetProperty("content", out var slotContent))
        {
            content = slotContent.GetString() ?? string.Empty;
        }
        else if (rev.TryGetProperty("content", out var legacyContent))
        {
            content = legacyContent.GetString() ?? string.Empty;
        }

        return new WikiPageData(canonicalTitle, content, revId, timestamp, Missing: false);
    }

    public async Task<string> ParseWikitextAsync(string wikitext, string? title = null, CancellationToken ct = default)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["action"] = "parse",
            ["text"] = wikitext,
            ["title"] = string.IsNullOrWhiteSpace(title) ? "Sandbox" : title.Trim(),
            ["contentmodel"] = "wikitext",
            ["pst"] = "1",
            ["disableeditsection"] = "1",
            ["format"] = "json",
            ["formatversion"] = "2"
        });

        using var resp = await _http.PostAsync(ApiEndpoint, form, ct);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);

        if (doc.RootElement.TryGetProperty("error", out var err))
        {
            throw new InvalidOperationException(err.GetProperty("info").GetString() ?? "Server parse failed.");
        }

        var html = doc.RootElement.GetProperty("parse").GetProperty("text").GetString() ?? string.Empty;
        if (Uri.TryCreate(ApiEndpoint, UriKind.Absolute, out var apiUri))
        {
            var origin = apiUri.GetLeftPart(UriPartial.Authority);
            html = html.Replace("src=\"//", "src=\"https://")
                       .Replace("href=\"/wiki/", $"href=\"{origin}/wiki/")
                       .Replace("src=\"/w/", $"src=\"{origin}/w/");
        }

        return html;
    }

    public async Task<WikiEditResult> PublishPageAsync(
        string title,
        string wikitext,
        string summary,
        bool minorEdit = false,
        bool botEdit = false,
        string? baseTimestamp = null,
        CancellationToken ct = default)
    {
        var tokenUrl = $"{ApiEndpoint}?action=query&meta=tokens&type=csrf&format=json&formatversion=2";
        var tokenJson = await _http.GetStringAsync(tokenUrl, ct);
        using var tokenDoc = JsonDocument.Parse(tokenJson);
        var csrfToken = tokenDoc.RootElement
            .GetProperty("query")
            .GetProperty("tokens")
            .GetProperty("csrftoken")
            .GetString() ?? throw new InvalidOperationException("Failed to obtain MediaWiki CSRF edit token.");

        var fields = new Dictionary<string, string>
        {
            ["action"] = "edit",
            ["title"] = title.Trim(),
            ["text"] = wikitext,
            ["summary"] = summary ?? string.Empty,
            ["token"] = csrfToken,
            ["format"] = "json",
            ["formatversion"] = "2"
        };

        if (!string.IsNullOrWhiteSpace(baseTimestamp))
        {
            fields["basetimestamp"] = baseTimestamp;
        }

        if (minorEdit)
        {
            fields["minor"] = "1";
        }

        if (botEdit)
        {
            fields["bot"] = "1";
        }

        using var form = new FormUrlEncodedContent(fields);
        using var resp = await _http.PostAsync(ApiEndpoint, form, ct);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(ct);
        using var editDoc = JsonDocument.Parse(body);

        if (editDoc.RootElement.TryGetProperty("error", out var err))
        {
            var code = err.TryGetProperty("code", out var c) ? c.GetString() : "error";
            var info = err.TryGetProperty("info", out var i) ? i.GetString() : "Unknown API error";
            return new WikiEditResult(false, title, 0, null, $"{code}: {info}");
        }

        var edit = editDoc.RootElement.GetProperty("edit");
        var result = edit.GetProperty("result").GetString() ?? "Unknown";
        var ok = string.Equals(result, "Success", StringComparison.OrdinalIgnoreCase);
        var newRev = edit.TryGetProperty("newrevid", out var nr) && nr.TryGetInt64(out var revVal) ? revVal : 0;
        var newTs = edit.TryGetProperty("newtimestamp", out var nt) ? nt.GetString() : null;
        var finalTitle = edit.TryGetProperty("title", out var ft) ? ft.GetString() ?? title : title;

        return new WikiEditResult(ok, finalTitle, newRev, newTs, result);
    }

    /// <summary>
    /// Queries MediaWiki API (prop=templates) to obtain all templates transcluded by a remote page (with continuation).
    /// </summary>
    public async Task<IReadOnlyList<WikiRemoteTemplateRef>> FetchPageTemplatesAsync(string pageTitle, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(pageTitle))
        {
            return [];
        }

        var results = new List<WikiRemoteTemplateRef>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? tlContinue = null;

        do
        {
            var url = $"{ApiEndpoint}?action=query&prop=templates&titles={Uri.EscapeDataString(pageTitle.Trim())}&tllimit=500&redirects=1&format=json&formatversion=2";
            if (!string.IsNullOrEmpty(tlContinue))
            {
                url += $"&tlcontinue={Uri.EscapeDataString(tlContinue)}";
            }

            var json = await _http.GetStringAsync(url, ct);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("query", out var q) &&
                q.TryGetProperty("pages", out var pages) &&
                pages.ValueKind == JsonValueKind.Array)
            {
                foreach (var page in pages.EnumerateArray())
                {
                    if (!page.TryGetProperty("templates", out var tpls) || tpls.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (var t in tpls.EnumerateArray())
                    {
                        var fullTitle = t.TryGetProperty("title", out var tEl) ? tEl.GetString() ?? "" : "";
                        var ns = t.TryGetProperty("ns", out var nsEl) && nsEl.TryGetInt32(out var nsVal) ? nsVal : 10;
                        if (string.IsNullOrWhiteSpace(fullTitle) || !seen.Add(fullTitle))
                        {
                            continue;
                        }

                        var clean = ns == 10
                            ? PageTemplateExtractor.NormalizeTemplateName(fullTitle)
                            : fullTitle;
                        results.Add(new WikiRemoteTemplateRef(fullTitle, clean, ns));
                    }
                }
            }

            tlContinue = doc.RootElement.TryGetProperty("continue", out var cont) &&
                         cont.TryGetProperty("tlcontinue", out var tlc)
                ? tlc.GetString()
                : null;
        }
        while (!string.IsNullOrEmpty(tlContinue));

        return results
            .OrderBy(r => r.Namespace == 10 ? 0 : 1)
            .ThenBy(r => r.CleanName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Fetches both the Template:... page source wikitext and (if supported by the server) official TemplateData parameter metadata.
    /// </summary>
    public async Task<WikiTemplateInspection> FetchTemplateSchemaAsync(string templateNameOrTitle, CancellationToken ct = default)
    {
        var fullTitle = PageTemplateExtractor.ToFullTemplatePageTitle(templateNameOrTitle);
        var cleanName = PageTemplateExtractor.NormalizeTemplateName(templateNameOrTitle);

        var pageData = await FetchPageAsync(fullTitle, ct);
        var description = string.Empty;
        var mergedParams = new List<TemplateParamItem>();
        var seenParams = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Try Extension:TemplateData API (available on Wikipedia and modern MediaWiki installs)
        try
        {
            var tdUrl = $"{ApiEndpoint}?action=templatedata&titles={Uri.EscapeDataString(pageData.Title)}&redirects=1&format=json";
            var tdJson = await _http.GetStringAsync(tdUrl, ct);
            using var tdDoc = JsonDocument.Parse(tdJson);
            if (tdDoc.RootElement.TryGetProperty("pages", out var pagesObj) && pagesObj.ValueKind == JsonValueKind.Object)
            {
                foreach (var pageProp in pagesObj.EnumerateObject())
                {
                    var pVal = pageProp.Value;
                    if (pVal.TryGetProperty("description", out var descEl))
                    {
                        description = ExtractInterfaceText(descEl);
                    }

                    if (pVal.TryGetProperty("params", out var paramsObj) && paramsObj.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var paramProp in paramsObj.EnumerateObject())
                        {
                            var key = paramProp.Name;
                            var info = paramProp.Value;
                            var defVal = info.TryGetProperty("default", out var dEl) ? ExtractInterfaceText(dEl) : string.Empty;
                            var pDesc = info.TryGetProperty("description", out var pdEl) ? ExtractInterfaceText(pdEl) : string.Empty;
                            var req = info.TryGetProperty("required", out var rEl) && rEl.ValueKind == JsonValueKind.True;
                            var hint = req && !string.IsNullOrEmpty(pDesc)
                                ? $"[Required] {pDesc}"
                                : (req ? "[Required]" : pDesc);

                            if (seenParams.Add(key))
                            {
                                mergedParams.Add(new TemplateParamItem
                                {
                                    Name = key,
                                    Value = defVal,
                                    Hint = hint
                                });
                            }
                        }
                    }
                    break;
                }
            }
        }
        catch
        {
            // Extension:TemplateData is optional on self-hosted wikis; fallback below handles raw {{{param}}} extraction
        }

        // 2. Merge any {{{param|default}}} placeholders discovered directly in the Template:... wikitext source
        if (!pageData.Missing && !string.IsNullOrWhiteSpace(pageData.Content))
        {
            foreach (var srcParam in PageTemplateExtractor.ExtractTemplateDefinitionParams(pageData.Content))
            {
                if (seenParams.Add(srcParam.Name))
                {
                    mergedParams.Add(srcParam);
                }
            }
        }

        return new WikiTemplateInspection(
            pageData.Title,
            cleanName,
            Exists: !pageData.Missing,
            description,
            pageData.Content,
            mergedParams);
    }

    private static string ExtractInterfaceText(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            return element.GetString() ?? string.Empty;
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in element.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.String)
                {
                    return prop.Value.GetString() ?? string.Empty;
                }
            }
        }

        return string.Empty;
    }

    public void Dispose()
    {
        _http.Dispose();
    }
}
