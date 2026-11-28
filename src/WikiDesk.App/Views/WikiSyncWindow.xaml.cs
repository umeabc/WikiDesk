using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WikiDesk.App.Models;
using WikiDesk.Core.I18n;
using WikiDesk.Core.MediaWikiApi;

namespace WikiDesk.App.Views;

public partial class WikiSyncWindow : Window
{
    private readonly ObservableCollection<WikiSiteProfile> _profiles = [];
    private readonly DocumentTabItem? _activeTab;
    private bool _suppressSelection;

    public MediaWikiClient? ActiveClient { get; private set; }
    public WikiSiteProfile? ActiveProfile { get; private set; }
    public WikiPageData? PulledPage { get; private set; }
    public WikiEditResult? PublishedResult { get; private set; }

    private static LocalizationService Loc => LocalizationService.Instance;

    public WikiSyncWindow(
        DocumentTabItem? activeTab,
        MediaWikiClient? existingClient,
        WikiSiteProfile? existingProfile,
        int initialTabIndex = 0)
    {
        InitializeComponent();
        _activeTab = activeTab;
        ActiveClient = existingClient;
        ActiveProfile = existingProfile;
        WorkflowTabs.SelectedIndex = initialTabIndex;

        EnsureDefaultProfiles();
        foreach (var p in App.Settings.WikiProfiles)
        {
            _profiles.Add(p);
        }

        ProfilesCombo.ItemsSource = _profiles;
        var selected = _profiles.FirstOrDefault(p => p.Id == (existingProfile?.Id ?? App.Settings.ActiveWikiProfileId))
                       ?? _profiles.FirstOrDefault();
        if (selected is not null)
        {
            ProfilesCombo.SelectedItem = selected;
        }

        if (activeTab is not null)
        {
            var suggestedTitle = !string.IsNullOrWhiteSpace(activeTab.RemotePageTitle)
                ? activeTab.RemotePageTitle
                : Path.GetFileNameWithoutExtension(activeTab.BaseTitle);
            PushTitleBox.Text = suggestedTitle;
            PullTitleBox.Text = suggestedTitle;
        }
    }

    private static void EnsureDefaultProfiles()
    {
        if (App.Settings.WikiProfiles.Count > 0)
        {
            return;
        }

        App.Settings.WikiProfiles.AddRange(
        [
            new WikiSiteProfile { Name = "Wikipedia (EN)", ApiUrl = "https://en.wikipedia.org/w/api.php" },
            new WikiSiteProfile { Name = "Wikipedia (简体中文)", ApiUrl = "https://zh.wikipedia.org/w/api.php" },
            new WikiSiteProfile { Name = "Wikipedia (日本語)", ApiUrl = "https://ja.wikipedia.org/w/api.php" },
            new WikiSiteProfile { Name = "Local MediaWiki", ApiUrl = "http://localhost/w/api.php" }
        ]);
        App.Settings.Save();
    }

    private void ProfilesCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection) return;
        if (ProfilesCombo.SelectedItem is WikiSiteProfile p)
        {
            ProfileNameBox.Text = p.Name;
            ApiUrlBox.Text = p.ApiUrl;
            UsernameBox.Text = p.Username;
            PasswordBox.Password = p.Password;
        }
    }

    private void NewProfile_Click(object sender, RoutedEventArgs e)
    {
        var p = new WikiSiteProfile
        {
            Name = "My MediaWiki",
            ApiUrl = "https://example.org/w/api.php"
        };
        _profiles.Add(p);
        App.Settings.WikiProfiles.Add(p);
        App.Settings.Save();
        ProfilesCombo.SelectedItem = p;
    }

    private WikiSiteProfile SaveCurrentFieldsToProfile()
    {
        var current = ProfilesCombo.SelectedItem as WikiSiteProfile;
        if (current is null)
        {
            current = new WikiSiteProfile();
            _profiles.Add(current);
            App.Settings.WikiProfiles.Add(current);
        }

        current.Name = string.IsNullOrWhiteSpace(ProfileNameBox.Text) ? "MediaWiki" : ProfileNameBox.Text.Trim();
        current.ApiUrl = ApiUrlBox.Text.Trim();
        current.Username = UsernameBox.Text.Trim();
        current.Password = PasswordBox.Password;

        App.Settings.ActiveWikiProfileId = current.Id;
        App.Settings.Save();

        _suppressSelection = true;
        var idx = _profiles.IndexOf(current);
        if (idx >= 0)
        {
            _profiles[idx] = current;
            ProfilesCombo.Items.Refresh();
            ProfilesCombo.SelectedItem = current;
        }
        _suppressSelection = false;
        return current;
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        SaveCurrentFieldsToProfile();
        ConnectionStatusText.Text = Loc["Ready"];
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (ProfilesCombo.SelectedItem is not WikiSiteProfile p || _profiles.Count <= 1) return;
        _profiles.Remove(p);
        App.Settings.WikiProfiles.Remove(p);
        App.Settings.Save();
        ProfilesCombo.SelectedIndex = 0;
    }

    private async Task<MediaWikiClient> EnsureConnectedClientAsync()
    {
        var profile = SaveCurrentFieldsToProfile();
        ActiveClient?.Dispose();
        var client = new MediaWikiClient(profile.ApiUrl);
        var info = await client.ConnectAndAuthenticateAsync(profile.Username, profile.Password);
        profile.ApiUrl = info.ResolvedApiUrl;
        ApiUrlBox.Text = info.ResolvedApiUrl;
        App.Settings.Save();

        ActiveClient = client;
        ActiveProfile = profile;

        ConnectionStatusText.Text = !string.IsNullOrEmpty(info.LoggedInUser)
            ? Loc.Format("Wiki_LoginSuccess", info.SiteName, info.Generator, info.LoggedInUser)
            : Loc.Format("Wiki_SiteOkAnon", info.SiteName, info.Generator);

        return client;
    }

    private async void TestLogin_Click(object sender, RoutedEventArgs e)
    {
        TestLoginBtn.IsEnabled = false;
        try
        {
            await EnsureConnectedClientAsync();
        }
        catch (Exception ex)
        {
            ConnectionStatusText.Text = ex.Message;
        }
        finally
        {
            TestLoginBtn.IsEnabled = true;
        }
    }

    private void SearchQueryBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            SearchRemote_Click(sender, e);
        }
    }

    private async void SearchRemote_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SearchQueryBox.Text)) return;
        try
        {
            var client = ActiveClient ?? await EnsureConnectedClientAsync();
            var hits = await client.SearchPagesAsync(SearchQueryBox.Text);
            SearchResultsList.ItemsSource = hits;
        }
        catch (Exception ex)
        {
            ConnectionStatusText.Text = ex.Message;
        }
    }

    private void SearchResultsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SearchResultsList.SelectedItem is WikiSearchHit hit)
        {
            PullTitleBox.Text = hit.Title;
        }
    }

    private void SearchResultsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SearchResultsList.SelectedItem is WikiSearchHit hit)
        {
            PullTitleBox.Text = hit.Title;
            PullPage_Click(sender, e);
        }
    }

    private async void PullPage_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(PullTitleBox.Text)) return;
        PullBtn.IsEnabled = false;
        try
        {
            var client = ActiveClient ?? await EnsureConnectedClientAsync();
            var page = await client.FetchPageAsync(PullTitleBox.Text);
            PulledPage = page;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "MediaWiki Pull Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            PullBtn.IsEnabled = true;
        }
    }

    private async void PublishActiveTab_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTab is null || string.IsNullOrWhiteSpace(PushTitleBox.Text)) return;
        PublishBtn.IsEnabled = false;
        try
        {
            var client = await EnsureConnectedClientAsync();
            var res = await client.PublishPageAsync(
                PushTitleBox.Text.Trim(),
                _activeTab.Document.Text,
                EditSummaryBox.Text.Trim(),
                MinorEditCheck.IsChecked == true,
                BotEditCheck.IsChecked == true,
                _activeTab.BaseTimestamp);

            if (!res.Success)
            {
                MessageBox.Show(this, res.Message, "Publish Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            PublishedResult = res;
            MessageBox.Show(this, Loc.Format("Wiki_PushSuccess", res.Title, res.NewRevisionId), "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "MediaWiki Publish Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            PublishBtn.IsEnabled = true;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
