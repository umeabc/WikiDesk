using System.Text.Json;
using WikiDesk.Core.I18n;
using WikiDesk.Core.MediaWikiApi;

namespace WikiDesk.Core.Config;

public sealed class WikiSnippet
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Custom";
    public string Content { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }
}

public sealed class AppSettings
{
    public string LanguageCode { get; set; } = AppLanguageExtensions.DetectFromSystem().ToCode();
    public bool DarkTheme { get; set; } = false;
    public double EditorFontSize { get; set; } = 14.0;
    public bool WordWrap { get; set; } = true;
    public bool SyncScroll { get; set; } = true;
    public bool UseServerPreview { get; set; } = false;
    public string? LastWorkspaceFolder { get; set; }
    public string? ActiveWikiProfileId { get; set; }
    public List<string> RecentFiles { get; set; } = [];
    public List<WikiSiteProfile> WikiProfiles { get; set; } = [];
    public List<WikiSnippet> CustomSnippets { get; set; } = [];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string DefaultSettingsPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WikiDesk", "settings.json");

    public static AppSettings Load(string? path = null)
    {
        var target = path ?? DefaultSettingsPath;
        try
        {
            if (File.Exists(target))
            {
                var json = File.ReadAllText(target);
                return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
        }
        catch
        {
            // Fallback to defaults if settings file is corrupted
        }

        return new AppSettings();
    }

    public void Save(string? path = null)
    {
        var target = path ?? DefaultSettingsPath;
        try
        {
            var dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(target, json);
        }
        catch
        {
            // Ignore IO lock failures during rapid saves
        }
    }
}
