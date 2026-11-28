using System.Text.Json.Serialization;
using WikiDesk.Core.Config;

namespace WikiDesk.Core.MediaWikiApi;

public sealed class WikiSiteProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Wikipedia (EN)";
    public string ApiUrl { get; set; } = "https://en.wikipedia.org/w/api.php";
    public string Username { get; set; } = string.Empty;
    public string ProtectedPassword { get; set; } = string.Empty;

    [JsonIgnore]
    public string Password
    {
        get => DpapiHelper.Unprotect(ProtectedPassword);
        set => ProtectedPassword = DpapiHelper.Protect(value);
    }

    public override string ToString() => $"{Name} ({ApiUrl})";
}

public sealed record WikiSiteInfo(string SiteName, string Generator, string BaseUrl, string ResolvedApiUrl, string? LoggedInUser);
public sealed record WikiSearchHit(string Title, string Snippet, int WordCount, string Timestamp);
public sealed record WikiPageData(string Title, string Content, long RevisionId, string? BaseTimestamp, bool Missing);
public sealed record WikiEditResult(bool Success, string Title, long NewRevisionId, string? NewTimestamp, string Message);
public sealed record WikiRemoteTemplateRef(string FullTitle, string CleanName, int Namespace);
public sealed record WikiTemplateInspection(
    string FullTitle,
    string CleanName,
    bool Exists,
    string Description,
    string SourceWikitext,
    IReadOnlyList<WikiDesk.Core.Wiki.TemplateParamItem> Parameters);

