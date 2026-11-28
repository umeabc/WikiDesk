using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WikiDesk.Core.Config;
using WikiDesk.Core.I18n;
using WikiDesk.Core.MediaWikiApi;
using WikiDesk.Core.Wiki;

namespace WikiDesk.App.Views;

public partial class PageTemplatesWindow : Window
{
    private readonly string _activeWikitext;
    private readonly Action? _onSnippetsChanged;
    private IReadOnlyList<ExtractedTemplateUsage> _localUsages = [];
    private IReadOnlyList<UniqueTemplateSummary> _localUnique = [];

    private IReadOnlyList<WikiRemoteTemplateRef> _remoteRefs = [];
    private IReadOnlyList<ExtractedTemplateUsage> _remoteDirectCalls = [];
    private WikiTemplateInspection? _lastInspectedRemoteSchema;
    private WikiSiteProfile? _lastUsedRemoteProfile;

    public ExtractedTemplateUsage? JumpTarget { get; private set; }
    public string? WikitextToInsertAtCursor { get; private set; }
    public (int StartOffset, int Length, string Replacement)? LocalReplacement { get; private set; }
    public (WikiSiteProfile Profile, string Title, string SourceWikitext)? TemplateSourceTabToOpen { get; private set; }

    private static LocalizationService Loc => LocalizationService.Instance;

    public PageTemplatesWindow(
        string activeWikitext,
        string? suggestedRemoteTitle,
        WikiSiteProfile? activeProfile,
        Action? onSnippetsChanged = null,
        int initialModeTab = 0)
    {
        InitializeComponent();
        _activeWikitext = activeWikitext;
        _onSnippetsChanged = onSnippetsChanged;
        ModeTabs.SelectedIndex = initialModeTab;

        EnsureDefaultProfiles();
        RemoteProfileCombo.ItemsSource = App.Settings.WikiProfiles;
        RemoteProfileCombo.SelectedItem = App.Settings.WikiProfiles.FirstOrDefault(p => p.Id == (activeProfile?.Id ?? App.Settings.ActiveWikiProfileId))
                                          ?? App.Settings.WikiProfiles.FirstOrDefault();

        RemotePageTitleBox.Text = string.IsNullOrWhiteSpace(suggestedRemoteTitle) ? "MediaWiki" : suggestedRemoteTitle;

        LoadLocalTemplates();
    }

    private static void EnsureDefaultProfiles()
    {
        if (App.Settings.WikiProfiles.Count > 0) return;
        App.Settings.WikiProfiles.AddRange(
        [
            new WikiSiteProfile { Name = "Wikipedia (EN)", ApiUrl = "https://en.wikipedia.org/w/api.php" },
            new WikiSiteProfile { Name = "Wikipedia (简体中文)", ApiUrl = "https://zh.wikipedia.org/w/api.php" },
            new WikiSiteProfile { Name = "Wikipedia (日本語)", ApiUrl = "https://ja.wikipedia.org/w/api.php" }
        ]);
        App.Settings.Save();
    }

    // --- TAB 1: Local Page Template Analysis ---

    private void LoadLocalTemplates()
    {
        _localUsages = PageTemplateExtractor.ExtractTemplateCalls(_activeWikitext);
        _localUnique = PageTemplateExtractor.SummarizeUniqueTemplates(_localUsages);

        LocalSummaryBanner.Text = Loc.Format("Pt_LocalSummary", _localUsages.Count, _localUnique.Count);
        LocalUniqueList.ItemsSource = _localUnique;
        LocalOccurrencesList.ItemsSource = _localUsages;

        if (_localOccurrencesHasItems())
        {
            LocalOccurrencesList.SelectedIndex = 0;
        }
    }

    private bool _localOccurrencesHasItems() => _localUsages.Count > 0;

    private void LocalUniqueList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LocalUniqueList.SelectedItem is not UniqueTemplateSummary summary)
        {
            return;
        }

        var filtered = _localUsages
            .Where(u => u.TemplateName.Equals(summary.TemplateName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        LocalOccurrencesList.ItemsSource = filtered;
        if (filtered.Count > 0)
        {
            LocalOccurrencesList.SelectedIndex = 0;
        }
    }

    private void LocalOccurrencesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LocalOccurrencesList.SelectedItem is ExtractedTemplateUsage usage)
        {
            LocalDetailBox.Text = FormatTemplateUsageDetail(usage);
        }
    }

    private void LocalOccurrencesList_MouseDoubleClick(object sender, MouseButtonEventArgs e) =>
        JumpToLocalCall_Click(sender, e);

    private static string FormatTemplateUsageDetail(ExtractedTemplateUsage usage)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Template : {{{{{usage.TemplateName}}}}}");
        sb.AppendLine($"Location : Line {usage.LineNumber} (offset {usage.StartOffset}, {usage.Length} chars)");
        sb.AppendLine($"Params   : {usage.ParameterCount}");
        if (usage.ParameterCount > 0)
        {
            sb.AppendLine();
            sb.AppendLine("--- Parsed Parameters ---");
            foreach (var p in usage.Model.Parameters)
            {
                sb.AppendLine($"  • {p.Name} = {p.Value}");
            }
        }
        sb.AppendLine();
        sb.AppendLine("--- Raw Wikitext Invocation ---");
        sb.Append(usage.RawCall);
        return sb.ToString();
    }

    private void JumpToLocalCall_Click(object sender, RoutedEventArgs e)
    {
        if (LocalOccurrencesList.SelectedItem is ExtractedTemplateUsage usage)
        {
            JumpTarget = usage;
            DialogResult = true;
        }
    }

    private void OpenLocalInHelper_Click(object sender, RoutedEventArgs e)
    {
        if (LocalOccurrencesList.SelectedItem is not ExtractedTemplateUsage usage)
        {
            return;
        }

        var helper = new TemplateHelperWindow(usage.Model, _onSnippetsChanged) { Owner = this };
        if (helper.ShowDialog() == true && !string.IsNullOrEmpty(helper.ResultWikitext))
        {
            LocalReplacement = (usage.StartOffset, usage.Length, helper.ResultWikitext);
            DialogResult = true;
        }
    }

    private void SaveLocalSelectedSnippet_Click(object sender, RoutedEventArgs e)
    {
        if (LocalOccurrencesList.SelectedItem is ExtractedTemplateUsage usage)
        {
            App.Settings.CustomSnippets.Add(new WikiSnippet
            {
                Name = $"{{{{{usage.TemplateName}}}}}",
                Category = "Extracted",
                Content = usage.Model.ToWikitext(),
                IsBuiltIn = false
            });
            App.Settings.Save();
            _onSnippetsChanged?.Invoke();
            LocalSummaryBanner.Text = Loc.Format("Pt_SavedSnippetsMsg", 1);
        }
    }

    private void SaveAllLocalSnippets_Click(object sender, RoutedEventArgs e)
    {
        if (_localUnique.Count == 0) return;
        foreach (var u in _localUnique)
        {
            App.Settings.CustomSnippets.Add(new WikiSnippet
            {
                Name = $"{{{{{u.TemplateName}}}}}",
                Category = "Extracted",
                Content = u.SampleModel.ToWikitext(),
                IsBuiltIn = false
            });
        }
        App.Settings.Save();
        _onSnippetsChanged?.Invoke();
        LocalSummaryBanner.Text = Loc.Format("Pt_SavedSnippetsMsg", _localUnique.Count);
    }

    private void CopyLocalList_Click(object sender, RoutedEventArgs e)
    {
        if (_localUnique.Count == 0) return;
        var sb = new StringBuilder();
        foreach (var u in _localUnique)
        {
            var paramList = u.DistinctParameterNames.Count > 0
                ? $" — params: {string.Join(", ", u.DistinctParameterNames)}"
                : string.Empty;
            sb.AppendLine($"* {{{{tl|{u.TemplateName}}}}} (×{u.UsageCount}){paramList}");
        }
        Clipboard.SetText(sb.ToString().TrimEnd());
    }

    // --- TAB 2: Remote MediaWiki Page Template Extraction ---

    private void RemotePageTitleBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            ReadRemoteTemplates_Click(sender, e);
        }
    }

    private async void ReadRemoteTemplates_Click(object sender, RoutedEventArgs e)
    {
        if (RemoteProfileCombo.SelectedItem is not WikiSiteProfile profile ||
            string.IsNullOrWhiteSpace(RemotePageTitleBox.Text))
        {
            return;
        }

        var pageTitle = RemotePageTitleBox.Text.Trim();
        ReadRemoteBtn.IsEnabled = false;
        try
        {
            using var client = new MediaWikiClient(profile.ApiUrl);
            await client.ConnectAndAuthenticateAsync(profile.Username, profile.Password);
            _lastUsedRemoteProfile = profile;

            var templatesTask = client.FetchPageTemplatesAsync(pageTitle);
            var pageTask = client.FetchPageAsync(pageTitle);
            await Task.WhenAll(templatesTask, pageTask);

            _remoteRefs = await templatesTask;
            var pageData = await pageTask;
            _remoteDirectCalls = PageTemplateExtractor.ExtractTemplateCalls(pageData.Content);
            _lastInspectedRemoteSchema = null;

            RemoteApiTemplatesList.ItemsSource = _remoteRefs;
            RemoteDirectCallsList.ItemsSource = _remoteDirectCalls;
            RemoteStatusText.Text = Loc.Format("Pt_RemoteResultStatus", pageData.Title, _remoteRefs.Count, _remoteDirectCalls.Count);

            if (_remoteDirectCalls.Count > 0)
            {
                RemoteDirectCallsList.SelectedIndex = 0;
            }
            else if (_remoteRefs.Count > 0)
            {
                RemoteApiTemplatesList.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            RemoteStatusText.Text = ex.Message;
        }
        finally
        {
            ReadRemoteBtn.IsEnabled = true;
        }
    }

    private void RemoteApiTemplatesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RemoteApiTemplatesList.SelectedItem is WikiRemoteTemplateRef r)
        {
            _lastInspectedRemoteSchema = null;
            var matchingDirect = _remoteDirectCalls
                .Where(c => c.TemplateName.Equals(r.CleanName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"Transcluded Page : {r.FullTitle}");
            sb.AppendLine($"Template Name    : {{{{{r.CleanName}}}}}");
            sb.AppendLine($"Direct Calls     : {matchingDirect.Count} in page wikitext");
            if (matchingDirect.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("--- First Direct Call in Page ---");
                sb.AppendLine(matchingDirect[0].RawCall);
            }
            sb.AppendLine();
            sb.AppendLine("(Click 'Inspect Template Source & Params' below to fetch TemplateData & Template:... source code)");
            RemoteDetailBox.Text = sb.ToString();
        }
    }

    private void RemoteApiTemplatesList_MouseDoubleClick(object sender, MouseButtonEventArgs e) =>
        FetchSelectedTemplateSchema_Click(sender, e);

    private void RemoteDirectCallsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RemoteDirectCallsList.SelectedItem is ExtractedTemplateUsage usage)
        {
            _lastInspectedRemoteSchema = null;
            RemoteDetailBox.Text = FormatTemplateUsageDetail(usage);
        }
    }

    private string? GetSelectedRemoteTemplateName()
    {
        if (RemoteApiTemplatesList.SelectedItem is WikiRemoteTemplateRef r && r.IsTemplateOrTransclusion())
        {
            return r.FullTitle;
        }
        if (RemoteDirectCallsList.SelectedItem is ExtractedTemplateUsage u)
        {
            return u.TemplateName;
        }
        return null;
    }

    private async void FetchSelectedTemplateSchema_Click(object sender, RoutedEventArgs e)
    {
        var targetName = GetSelectedRemoteTemplateName();
        if (string.IsNullOrWhiteSpace(targetName) || RemoteProfileCombo.SelectedItem is not WikiSiteProfile profile)
        {
            return;
        }

        FetchSchemaBtn.IsEnabled = false;
        try
        {
            using var client = new MediaWikiClient(profile.ApiUrl);
            await client.ConnectAndAuthenticateAsync(profile.Username, profile.Password);
            _lastUsedRemoteProfile = profile;

            var schema = await client.FetchTemplateSchemaAsync(targetName);
            _lastInspectedRemoteSchema = schema;
            RemoteStatusText.Text = Loc.Format("Pt_SchemaLoadedStatus", schema.FullTitle, schema.Parameters.Count);

            var sb = new StringBuilder();
            sb.AppendLine($"Template Page : {schema.FullTitle} {(schema.Exists ? "" : "[Missing]")}");
            if (!string.IsNullOrWhiteSpace(schema.Description))
            {
                sb.AppendLine($"Description   : {schema.Description}");
            }
            sb.AppendLine($"Parameters    : {schema.Parameters.Count}");
            if (schema.Parameters.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("--- Discovered Parameters (TemplateData + {{{source}}}) ---");
                foreach (var p in schema.Parameters)
                {
                    var note = string.IsNullOrWhiteSpace(p.Hint) ? "" : $"  ({p.Hint})";
                    sb.AppendLine($"  • {p.Name}{(string.IsNullOrEmpty(p.Value) ? "" : $" = {p.Value}")}{note}");
                }
            }
            if (!string.IsNullOrWhiteSpace(schema.SourceWikitext))
            {
                sb.AppendLine();
                sb.AppendLine("--- Remote Template:... Source Wikitext ---");
                sb.Append(schema.SourceWikitext);
            }

            RemoteDetailBox.Text = sb.ToString();
        }
        catch (Exception ex)
        {
            RemoteStatusText.Text = ex.Message;
        }
        finally
        {
            FetchSchemaBtn.IsEnabled = true;
        }
    }

    private TemplateCallModel? BuildRemoteTemplateModel()
    {
        if (_lastInspectedRemoteSchema is { } schema)
        {
            return new TemplateCallModel
            {
                TemplateName = schema.CleanName,
                BlockFormat = schema.Parameters.Count >= 3,
                AlignEquals = true,
                Parameters = schema.Parameters.Select(p => new TemplateParamItem
                {
                    Name = p.Name,
                    Value = p.Value,
                    Hint = p.Hint
                }).ToList()
            };
        }

        if (RemoteDirectCallsList.SelectedItem is ExtractedTemplateUsage usage)
        {
            return usage.Model;
        }

        if (RemoteApiTemplatesList.SelectedItem is WikiRemoteTemplateRef r)
        {
            return new TemplateCallModel
            {
                TemplateName = r.CleanName,
                BlockFormat = true,
                AlignEquals = true
            };
        }

        return null;
    }

    private void OpenRemoteInHelper_Click(object sender, RoutedEventArgs e)
    {
        var model = BuildRemoteTemplateModel();
        if (model is null) return;

        var helper = new TemplateHelperWindow(model, _onSnippetsChanged) { Owner = this };
        if (helper.ShowDialog() == true && !string.IsNullOrEmpty(helper.ResultWikitext))
        {
            WikitextToInsertAtCursor = helper.ResultWikitext;
            DialogResult = true;
        }
    }

    private async void OpenRemoteTemplateSourceInTab_Click(object sender, RoutedEventArgs e)
    {
        if (RemoteProfileCombo.SelectedItem is not WikiSiteProfile profile) return;

        if (_lastInspectedRemoteSchema is { Exists: true } loaded)
        {
            TemplateSourceTabToOpen = (profile, loaded.FullTitle, loaded.SourceWikitext);
            DialogResult = true;
            return;
        }

        var targetName = GetSelectedRemoteTemplateName();
        if (string.IsNullOrWhiteSpace(targetName)) return;

        try
        {
            using var client = new MediaWikiClient(profile.ApiUrl);
            await client.ConnectAndAuthenticateAsync(profile.Username, profile.Password);
            var schema = await client.FetchTemplateSchemaAsync(targetName);
            TemplateSourceTabToOpen = (profile, schema.FullTitle, schema.SourceWikitext);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            RemoteStatusText.Text = ex.Message;
        }
    }

    private void SaveRemoteTemplateSnippet_Click(object sender, RoutedEventArgs e)
    {
        var model = BuildRemoteTemplateModel();
        if (model is null) return;

        App.Settings.CustomSnippets.Add(new WikiSnippet
        {
            Name = $"{{{{{model.TemplateName}}}}}",
            Category = "Remote Wiki",
            Content = model.ToWikitext(),
            IsBuiltIn = false
        });
        App.Settings.Save();
        _onSnippetsChanged?.Invoke();
        RemoteStatusText.Text = Loc.Format("Pt_SavedSnippetsMsg", 1);
    }

    private void CopyRemoteList_Click(object sender, RoutedEventArgs e)
    {
        if (_remoteRefs.Count == 0 && _remoteDirectCalls.Count == 0) return;
        var sb = new StringBuilder();
        foreach (var r in _remoteRefs)
        {
            sb.AppendLine($"* [[{r.FullTitle}]]");
        }
        if (sb.Length == 0)
        {
            foreach (var c in _remoteDirectCalls)
            {
                sb.AppendLine($"* {{{{{c.TemplateName}}}}}");
            }
        }
        Clipboard.SetText(sb.ToString().TrimEnd());
    }

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}

internal static class WikiRemoteTemplateRefExtensions
{
    public static bool IsTemplateOrTransclusion(this WikiRemoteTemplateRef r) => !string.IsNullOrWhiteSpace(r.FullTitle);
}
