using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using WikiDesk.App.Highlighting;
using WikiDesk.App.Models;
using WikiDesk.App.Themes;
using WikiDesk.App.Views;
using WikiDesk.Core.Config;
using WikiDesk.Core.Converters;
using WikiDesk.Core.I18n;
using WikiDesk.Core.MediaWikiApi;
using WikiDesk.Core.Wiki;

namespace WikiDesk.App;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<DocumentTabItem> _tabs = [];
    private readonly List<WorkspaceFileEntry> _allWorkspaceFiles = [];
    private readonly DispatcherTimer _previewDebounceTimer;
    private DocumentTabItem? _activeTab;
    private bool _webViewReady;
    private bool _switchingTabs;
    private MediaWikiClient? _connectedWikiClient;
    private WikiSiteProfile? _connectedProfile;

    private static LocalizationService Loc => LocalizationService.Instance;

    public MainWindow()
    {
        InitializeComponent();

        TabsStrip.ItemsSource = _tabs;
        WikiEditor.FontSize = App.Settings.EditorFontSize;
        WikiEditor.WordWrap = App.Settings.WordWrap;
        MenuWordWrap.IsChecked = App.Settings.WordWrap;
        MenuSyncScroll.IsChecked = App.Settings.SyncScroll;
        MenuDarkTheme.IsChecked = App.Settings.DarkTheme;
        MenuServerPreview.IsChecked = App.Settings.UseServerPreview;

        ApplyEditorHighlighting();
        RegisterKeyboardShortcuts();
        RefreshSnippetsList();

        WikiEditor.TextArea.Caret.PositionChanged += (_, _) => UpdateStatusBar();
        WikiEditor.TextArea.TextView.ScrollOffsetChanged += (_, _) => SyncScrollToPreview();

        _previewDebounceTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(140)
        };
        _previewDebounceTimer.Tick += async (_, _) =>
        {
            _previewDebounceTimer.Stop();
            await RenderPreviewAsync();
        };

        Loc.LanguageChanged += OnLanguageChanged;
        UpdateLanguageMenuChecks();
        UpdateWikiStatusBadge();

        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await InitializeWebViewAsync();

        if (!string.IsNullOrWhiteSpace(App.Settings.LastWorkspaceFolder) &&
            Directory.Exists(App.Settings.LastWorkspaceFolder))
        {
            LoadWorkspaceFolder(App.Settings.LastWorkspaceFolder);
        }

        if (_tabs.Count == 0)
        {
            var welcomeTab = new DocumentTabItem(Loc["Welcome_SampleWikitext"])
            {
                CustomTitle = "Welcome.wiki",
                IsDirty = false
            };
            AddAndSelectTab(welcomeTab);
        }
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            var userDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WikiDesk",
                "WebView2Data");
            Directory.CreateDirectory(userDataDir);

            var env = await CoreWebView2Environment.CreateAsync(null, userDataDir);
            await PreviewWebView.EnsureCoreWebView2Async(env);
            PreviewWebView.CoreWebView2.Settings.IsStatusBarEnabled = false;
            PreviewWebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
            PreviewWebView.CoreWebView2.NavigationStarting += Preview_NavigationStarting;
            _webViewReady = true;
            await RenderPreviewAsync();
        }
        catch
        {
            _webViewReady = false;
            PreviewWebView.Visibility = Visibility.Collapsed;
            FallbackPreviewBox.Visibility = Visibility.Visible;
            await RenderPreviewAsync();
        }
    }

    private void Preview_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (e.Uri.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            e.Uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            e.Cancel = true;
            try
            {
                Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
            }
            catch
            {
                // Ignore shell launch errors
            }
        }
    }

    private void RegisterKeyboardShortcuts()
    {
        AddKeyBinding(Key.N, ModifierKeys.Control, () => NewTab_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.O, ModifierKeys.Control, () => OpenFile_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.S, ModifierKeys.Control, () => SaveFile_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.S, ModifierKeys.Control | ModifierKeys.Shift, () => SaveFileAs_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.W, ModifierKeys.Control, () => CloseActiveTab_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.F, ModifierKeys.Control, () => ToggleFindBar_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.H, ModifierKeys.Control, () => ToggleFindBar_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.B, ModifierKeys.Control, () => InsertBold_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.I, ModifierKeys.Control, () => InsertItalic_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.K, ModifierKeys.Control, () => InsertInternalLink_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.T, ModifierKeys.Control, () => OpenTableEditor_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.T, ModifierKeys.Control | ModifierKeys.Shift, () => OpenPageTemplates_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.J, ModifierKeys.Control, () => OpenTemplateHelper_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.M, ModifierKeys.Control, () => OpenWikiSync_Click(this, new RoutedEventArgs()));
        AddKeyBinding(Key.V, ModifierKeys.Control | ModifierKeys.Shift, () => SmartPaste_Click(this, new RoutedEventArgs()));

        // Also intercept Ctrl+Shift+V inside AvalonEdit TextArea
        WikiEditor.TextArea.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.V && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                e.Handled = true;
                SmartPaste_Click(this, new RoutedEventArgs());
            }
            else if (e.Key == Key.B && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                InsertBold_Click(this, new RoutedEventArgs());
            }
            else if (e.Key == Key.I && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                InsertItalic_Click(this, new RoutedEventArgs());
            }
            else if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                InsertInternalLink_Click(this, new RoutedEventArgs());
            }
            else if (e.Key == Key.T && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                e.Handled = true;
                OpenPageTemplates_Click(this, new RoutedEventArgs());
            }
            else if (e.Key == Key.T && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                OpenTableEditor_Click(this, new RoutedEventArgs());
            }
            else if (e.Key == Key.J && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                OpenTemplateHelper_Click(this, new RoutedEventArgs());
            }
        };
    }

    private void AddKeyBinding(Key key, ModifierKeys modifiers, Action action)
    {
        var cmd = new RoutedCommand();
        CommandBindings.Add(new CommandBinding(cmd, (_, _) => action()));
        InputBindings.Add(new KeyBinding(cmd, key, modifiers));
    }

    // --- Tab Management ---

    public void AddAndSelectTab(DocumentTabItem tab)
    {
        _tabs.Add(tab);
        TabsStrip.SelectedItem = tab;
    }

    private void TabsStrip_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TabsStrip.SelectedItem is not DocumentTabItem nextTab)
        {
            return;
        }

        _switchingTabs = true;
        try
        {
            if (_activeTab is not null)
            {
                _activeTab.CaretOffset = WikiEditor.CaretOffset;
                _activeTab.VerticalScrollOffset = WikiEditor.VerticalOffset;
            }

            _activeTab = nextTab;
            WikiEditor.Document = _activeTab.Document;
            WikiEditor.CaretOffset = Math.Clamp(_activeTab.CaretOffset, 0, WikiEditor.Document.TextLength);
            WikiEditor.ScrollToVerticalOffset(_activeTab.VerticalScrollOffset);
            UpdateOutline();
            UpdateStatusBar();
            _previewDebounceTimer.Stop();
            _previewDebounceTimer.Start();
        }
        finally
        {
            _switchingTabs = false;
        }
    }

    private void NewTab_Click(object sender, RoutedEventArgs e)
    {
        AddAndSelectTab(new DocumentTabItem(string.Empty));
        WikiEditor.Focus();
    }

    private void TabCloseBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: DocumentTabItem tab })
        {
            CloseTab(tab);
        }
    }

    private void CloseActiveTab_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTab is not null)
        {
            CloseTab(_activeTab);
        }
    }

    private bool CloseTab(DocumentTabItem tab)
    {
        if (tab.IsDirty)
        {
            var res = MessageBox.Show(
                this,
                Loc.Format("Dlg_ConfirmUnsaved", tab.BaseTitle),
                Loc["Dlg_ConfirmUnsavedTitle"],
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (res == MessageBoxResult.Cancel)
            {
                return false;
            }

            if (res == MessageBoxResult.Yes && !SaveTab(tab, forceSaveAs: false))
            {
                return false;
            }
        }

        var idx = _tabs.IndexOf(tab);
        _tabs.Remove(tab);

        if (_tabs.Count == 0)
        {
            AddAndSelectTab(new DocumentTabItem(string.Empty));
        }
        else if (TabsStrip.SelectedItem is null)
        {
            TabsStrip.SelectedIndex = Math.Clamp(idx - 1, 0, _tabs.Count - 1);
        }

        return true;
    }

    // --- File & Workspace Operations ---

    private void OpenFile_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "MediaWiki & Document Files (*.wiki;*.mediawiki;*.txt;*.md;*.docx;*.html;*.csv)|*.wiki;*.mediawiki;*.txt;*.md;*.docx;*.html;*.csv|All Files (*.*)|*.*"
        };

        if (dlg.ShowDialog(this) == true)
        {
            OpenFilePath(dlg.FileName);
        }
    }

    public void OpenFilePath(string path)
    {
        var existing = _tabs.FirstOrDefault(t => string.Equals(t.FilePath, path, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            TabsStrip.SelectedItem = existing;
            return;
        }

        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext is ".docx" or ".html" or ".htm" or ".csv" or ".tsv")
        {
            var converted = SmartClipboardConverter.ConvertFileAuto(path);
            var importedTab = new DocumentTabItem(converted)
            {
                CustomTitle = Path.GetFileNameWithoutExtension(path) + ".wiki",
                IsDirty = true
            };
            AddAndSelectTab(importedTab);
            return;
        }

        var text = File.ReadAllText(path, Encoding.UTF8);
        var tab = new DocumentTabItem(text)
        {
            FilePath = path,
            IsDirty = false
        };
        AddAndSelectTab(tab);
    }

    private void SaveFile_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTab is not null)
        {
            SaveTab(_activeTab, forceSaveAs: false);
        }
    }

    private void SaveFileAs_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTab is not null)
        {
            SaveTab(_activeTab, forceSaveAs: true);
        }
    }

    private bool SaveTab(DocumentTabItem tab, bool forceSaveAs)
    {
        var targetPath = tab.FilePath;
        if (forceSaveAs || string.IsNullOrWhiteSpace(targetPath))
        {
            var suggested = !string.IsNullOrWhiteSpace(tab.RemotePageTitle)
                ? SanitizeFileName(tab.RemotePageTitle) + ".wiki"
                : tab.BaseTitle;

            var dlg = new SaveFileDialog
            {
                FileName = suggested,
                DefaultExt = ".wiki",
                Filter = "MediaWiki Wikitext (*.wiki;*.mediawiki)|*.wiki;*.mediawiki|Text File (*.txt)|*.txt|All Files (*.*)|*.*"
            };

            if (dlg.ShowDialog(this) != true)
            {
                return false;
            }

            targetPath = dlg.FileName;
        }

        File.WriteAllText(targetPath, tab.Document.Text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        tab.FilePath = targetPath;
        tab.IsDirty = false;
        SetStatusMessage(Loc.Format("Status_Saved", Path.GetFileName(targetPath)));
        return true;
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        return name;
    }

    private void ExportHtml_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTab is null) return;
        var dlg = new SaveFileDialog
        {
            FileName = Path.GetFileNameWithoutExtension(_activeTab.BaseTitle) + ".html",
            DefaultExt = ".html",
            Filter = "HTML Document (*.html)|*.html"
        };

        if (dlg.ShowDialog(this) == true)
        {
            var html = WikitextRenderer.RenderFullHtmlDocument(_activeTab.Document.Text, BuildRenderOptions());
            File.WriteAllText(dlg.FileName, html, Encoding.UTF8);
            SetStatusMessage(Loc.Format("Status_ExportedHtml", Path.GetFileName(dlg.FileName)));
        }
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog();
        if (dlg.ShowDialog(this) == true)
        {
            LoadWorkspaceFolder(dlg.FolderName);
        }
    }

    private void RefreshFolder_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(App.Settings.LastWorkspaceFolder) &&
            Directory.Exists(App.Settings.LastWorkspaceFolder))
        {
            LoadWorkspaceFolder(App.Settings.LastWorkspaceFolder);
        }
    }

    private void LoadWorkspaceFolder(string folder)
    {
        App.Settings.LastWorkspaceFolder = folder;
        _allWorkspaceFiles.Clear();

        string[] allowed = [".wiki", ".mediawiki", ".txt", ".md"];
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories).Take(500))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (allowed.Contains(ext))
                {
                    var rel = Path.GetRelativePath(folder, file);
                    _allWorkspaceFiles.Add(new WorkspaceFileEntry(Path.GetFileName(file), file, rel));
                }
            }
        }
        catch
        {
            // Ignore inaccessible subfolders
        }

        ApplyFolderFilter();
    }

    private void FolderFilterBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFolderFilter();

    private void ApplyFolderFilter()
    {
        var q = FolderFilterBox.Text.Trim();
        FolderFilesList.ItemsSource = string.IsNullOrEmpty(q)
            ? _allWorkspaceFiles.ToList()
            : _allWorkspaceFiles.Where(f => f.RelativePath.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private void FolderFilesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FolderFilesList.SelectedItem is WorkspaceFileEntry entry && File.Exists(entry.FullPath))
        {
            OpenFilePath(entry.FullPath);
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) &&
            e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            foreach (var p in paths)
            {
                if (Directory.Exists(p))
                {
                    LoadWorkspaceFolder(p);
                }
                else if (File.Exists(p))
                {
                    OpenFilePath(p);
                }
            }
        }
    }

    // --- Editor Changes, Live Preview, Outline & Sync Scroll ---

    private void WikiEditor_TextChanged(object sender, EventArgs e)
    {
        if (_switchingTabs) return;
        UpdateOutline();
        UpdateStatusBar();
        _previewDebounceTimer.Stop();
        _previewDebounceTimer.Start();
    }

    private WikitextRenderOptions BuildRenderOptions()
    {
        var baseDir = _activeTab?.FilePath is { } fp
            ? Path.GetDirectoryName(fp)
            : App.Settings.LastWorkspaceFolder;

        var title = _activeTab?.RemotePageTitle ?? string.Empty;
        return new WikitextRenderOptions
        {
            DarkMode = ThemeManager.IsDark,
            LocalBaseDirectory = baseDir,
            ArticleTitle = title
        };
    }

    private async Task RenderPreviewAsync()
    {
        if (_activeTab is null) return;
        var wikitext = _activeTab.Document.Text;
        var opts = BuildRenderOptions();

        string html;
        if (App.Settings.UseServerPreview && _connectedWikiClient is not null)
        {
            PreviewModeBadge.Text = Loc["Preview_ServerMode"];
            try
            {
                var parsedBody = await _connectedWikiClient.ParseWikitextAsync(wikitext, _activeTab.RemotePageTitle);
                html = WikitextRenderer.WrapWithVectorShell(parsedBody, opts);
            }
            catch
            {
                html = WikitextRenderer.RenderFullHtmlDocument(wikitext, opts);
            }
        }
        else
        {
            PreviewModeBadge.Text = Loc["Preview_LocalMode"];
            html = WikitextRenderer.RenderFullHtmlDocument(wikitext, opts);
        }

        if (_webViewReady && PreviewWebView.CoreWebView2 is not null)
        {
            PreviewWebView.NavigateToString(html);
        }
        else
        {
            FallbackPreviewBox.Text = html;
        }
    }

    private async void ForceRefreshPreview_Click(object sender, RoutedEventArgs e) => await RenderPreviewAsync();

    private async void SyncScrollToPreview()
    {
        if (!App.Settings.SyncScroll || !_webViewReady || PreviewWebView.CoreWebView2 is null)
        {
            return;
        }

        var tv = WikiEditor.TextArea.TextView;
        var scrollable = Math.Max(1.0, tv.DocumentHeight - WikiEditor.ViewportHeight);
        var ratio = Math.Clamp(WikiEditor.VerticalOffset / scrollable, 0.0, 1.0);

        try
        {
            await PreviewWebView.ExecuteScriptAsync(
                $"if (window.scrollToRatio) window.scrollToRatio({ratio.ToString(System.Globalization.CultureInfo.InvariantCulture)});");
        }
        catch
        {
            // Ignore transient script execution before DOM ready
        }
    }

    private void UpdateOutline()
    {
        var text = WikiEditor.Text;
        OutlineList.ItemsSource = OutlineExtractor.Extract(text);
        PageTemplatesSidebarList.ItemsSource = PageTemplateExtractor.ExtractTemplateCalls(text);
    }

    private void PageTemplatesSidebarList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PageTemplatesSidebarList.SelectedItem is ExtractedTemplateUsage usage)
        {
            JumpToTemplateUsage(usage);
        }
    }

    private void PageTemplatesSidebarList_MouseDoubleClick(object sender, MouseButtonEventArgs e) =>
        EditSidebarTemplate_Click(sender, e);

    private void EditSidebarTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (PageTemplatesSidebarList.SelectedItem is not ExtractedTemplateUsage usage)
        {
            return;
        }

        var win = new TemplateHelperWindow(usage.Model, RefreshSnippetsList) { Owner = this };
        if (win.ShowDialog() == true && !string.IsNullOrEmpty(win.ResultWikitext))
        {
            WikiEditor.Document.Replace(usage.StartOffset, usage.Length, win.ResultWikitext);
        }
    }

    private void JumpToTemplateUsage(ExtractedTemplateUsage usage)
    {
        var start = Math.Clamp(usage.StartOffset, 0, WikiEditor.Document.TextLength);
        var len = Math.Clamp(usage.Length, 0, Math.Max(0, WikiEditor.Document.TextLength - start));
        WikiEditor.Select(start, len);
        WikiEditor.ScrollToLine(usage.LineNumber);
        WikiEditor.Focus();
    }

    private async void OutlineList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (OutlineList.SelectedItem is not OutlineItem item)
        {
            return;
        }

        var targetOffset = Math.Clamp(item.Offset, 0, WikiEditor.Document.TextLength);
        WikiEditor.CaretOffset = targetOffset;
        WikiEditor.ScrollToLine(item.LineNumber);
        WikiEditor.Focus();

        if (_webViewReady && PreviewWebView.CoreWebView2 is not null)
        {
            try
            {
                await PreviewWebView.ExecuteScriptAsync($"if (window.scrollToAnchor) window.scrollToAnchor('{item.AnchorId}');");
            }
            catch
            {
                // Ignore
            }
        }
    }

    // --- Snippets Sidebar ---

    public void RefreshSnippetsList()
    {
        var all = new List<WikiSnippet>();
        all.AddRange(TemplateParser.GetBuiltInSnippets());
        all.AddRange(App.Settings.CustomSnippets);
        SnippetsList.ItemsSource = all;
    }

    private void SnippetsList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => InsertSelectedSnippet_Click(sender, e);

    private void InsertSelectedSnippet_Click(object sender, RoutedEventArgs e)
    {
        if (SnippetsList.SelectedItem is WikiSnippet snippet)
        {
            InsertAtCursor(snippet.Content + "\n");
        }
    }

    private void DeleteSelectedSnippet_Click(object sender, RoutedEventArgs e)
    {
        if (SnippetsList.SelectedItem is WikiSnippet { IsBuiltIn: false } custom)
        {
            App.Settings.CustomSnippets.Remove(custom);
            App.Settings.Save();
            RefreshSnippetsList();
        }
    }

    // --- Formatting & Insert Helpers ---

    private void WrapSelection(string prefix, string suffix, string placeholder)
    {
        var selLen = WikiEditor.SelectionLength;
        if (selLen > 0)
        {
            var selected = WikiEditor.SelectedText;
            var replacement = prefix + selected + suffix;
            WikiEditor.Document.Replace(WikiEditor.SelectionStart, selLen, replacement);
        }
        else
        {
            var offset = WikiEditor.CaretOffset;
            var full = prefix + placeholder + suffix;
            WikiEditor.Document.Insert(offset, full);
            WikiEditor.Select(offset + prefix.Length, placeholder.Length);
        }
        WikiEditor.Focus();
    }

    public void InsertAtCursor(string text)
    {
        if (WikiEditor.SelectionLength > 0)
        {
            WikiEditor.Document.Replace(WikiEditor.SelectionStart, WikiEditor.SelectionLength, text);
        }
        else
        {
            WikiEditor.Document.Insert(WikiEditor.CaretOffset, text);
        }
        WikiEditor.Focus();
    }

    private void InsertH2_Click(object sender, RoutedEventArgs e) => WrapSelection("\n== ", " ==\n", "Section Title");
    private void InsertH3_Click(object sender, RoutedEventArgs e) => WrapSelection("\n=== ", " ===\n", "Sub-heading");
    private void InsertH4_Click(object sender, RoutedEventArgs e) => WrapSelection("\n==== ", " ====\n", "Heading 4");
    private void InsertBold_Click(object sender, RoutedEventArgs e) => WrapSelection("'''", "'''", "bold text");
    private void InsertItalic_Click(object sender, RoutedEventArgs e) => WrapSelection("''", "''", "italic text");
    private void InsertUnderline_Click(object sender, RoutedEventArgs e) => WrapSelection("<u>", "</u>", "underlined");
    private void InsertStrike_Click(object sender, RoutedEventArgs e) => WrapSelection("<s>", "</s>", "strikethrough");
    private void InsertCode_Click(object sender, RoutedEventArgs e) => WrapSelection("<syntaxhighlight lang=\"text\">\n", "\n</syntaxhighlight>", "code");
    private void InsertNowiki_Click(object sender, RoutedEventArgs e) => WrapSelection("<nowiki>", "</nowiki>", "raw [[wikitext]]");
    private void InsertInternalLink_Click(object sender, RoutedEventArgs e) => WrapSelection("[[", "]]", "Page Title|Display Text");
    private void InsertExternalLink_Click(object sender, RoutedEventArgs e) => WrapSelection("[https://example.org ", "]", "Link Label");
    private void InsertImage_Click(object sender, RoutedEventArgs e) => WrapSelection("[[File:", "|thumb|Caption]]", "Example.png");
    private void InsertRef_Click(object sender, RoutedEventArgs e) => WrapSelection("<ref>", "</ref>", "Reference citation");
    private void InsertRefList_Click(object sender, RoutedEventArgs e) => InsertAtCursor("\n== References ==\n<references />\n");
    private void InsertBullet_Click(object sender, RoutedEventArgs e) => InsertAtCursor("\n* Item 1\n* Item 2\n");
    private void InsertNumber_Click(object sender, RoutedEventArgs e) => InsertAtCursor("\n# Step 1\n# Step 2\n");
    private void InsertCategory_Click(object sender, RoutedEventArgs e) => WrapSelection("\n[[Category:", "]]", "General");
    private void InsertRedirect_Click(object sender, RoutedEventArgs e) => WrapSelection("#REDIRECT [[", "]]\n", "Target Page");
    private void InsertComment_Click(object sender, RoutedEventArgs e) => WrapSelection("<!-- ", " -->", "comment");

    private void Undo_Click(object sender, RoutedEventArgs e) { if (WikiEditor.CanUndo) WikiEditor.Undo(); }
    private void Redo_Click(object sender, RoutedEventArgs e) { if (WikiEditor.CanRedo) WikiEditor.Redo(); }
    private void Cut_Click(object sender, RoutedEventArgs e) => WikiEditor.Cut();
    private void Copy_Click(object sender, RoutedEventArgs e) => WikiEditor.Copy();
    private void PastePlain_Click(object sender, RoutedEventArgs e) => WikiEditor.Paste();
    private void SelectAll_Click(object sender, RoutedEventArgs e) => WikiEditor.SelectAll();

    private void SmartPaste_Click(object sender, RoutedEventArgs e)
    {
        var html = Clipboard.ContainsText(TextDataFormat.Html) ? Clipboard.GetText(TextDataFormat.Html) : null;
        var plain = Clipboard.ContainsText() ? Clipboard.GetText() : null;
        var converted = SmartClipboardConverter.ConvertClipboardOrText(html, plain);
        if (!string.IsNullOrEmpty(converted))
        {
            InsertAtCursor(converted);
            SetStatusMessage(Loc["Status_SmartPasted"]);
        }
    }

    // --- Find & Replace ---

    private void ToggleFindBar_Click(object sender, RoutedEventArgs e)
    {
        FindReplaceBar.Visibility = FindReplaceBar.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;

        if (FindReplaceBar.Visibility == Visibility.Visible)
        {
            if (WikiEditor.SelectionLength > 0 && !WikiEditor.SelectedText.Contains('\n'))
            {
                FindBox.Text = WikiEditor.SelectedText;
            }
            FindBox.Focus();
            FindBox.SelectAll();
            UpdateFindMatchesCount();
        }
    }

    private void CloseFindBar_Click(object sender, RoutedEventArgs e)
    {
        FindReplaceBar.Visibility = Visibility.Collapsed;
        WikiEditor.Focus();
    }

    private void FindBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            if (Keyboard.Modifiers == ModifierKeys.Shift) FindPrev_Click(sender, e);
            else FindNext_Click(sender, e);
        }
        else if (e.Key == Key.Escape)
        {
            CloseFindBar_Click(sender, e);
        }
    }

    private void FindBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateFindMatchesCount();
    private void FindOptions_Changed(object sender, RoutedEventArgs e) => UpdateFindMatchesCount();

    private Regex? BuildFindRegex()
    {
        var query = FindBox.Text;
        if (string.IsNullOrEmpty(query)) return null;

        var opts = FindCaseCheck.IsChecked == true ? RegexOptions.Multiline : (RegexOptions.IgnoreCase | RegexOptions.Multiline);
        var pattern = FindRegexCheck.IsChecked == true ? query : Regex.Escape(query);
        try
        {
            return new Regex(pattern, opts);
        }
        catch
        {
            return null;
        }
    }

    private void UpdateFindMatchesCount()
    {
        var rx = BuildFindRegex();
        if (rx is null)
        {
            FindMatchesLabel.Text = string.Empty;
            return;
        }

        var count = rx.Matches(WikiEditor.Text).Count;
        FindMatchesLabel.Text = count > 0
            ? Loc.Format("Find_MatchesCount", count)
            : Loc["Find_NoMatches"];
    }

    private void FindNext_Click(object sender, RoutedEventArgs e)
    {
        var rx = BuildFindRegex();
        if (rx is null) return;
        var text = WikiEditor.Text;
        var startPos = Math.Min(WikiEditor.SelectionStart + WikiEditor.SelectionLength, text.Length);
        var match = rx.Match(text, startPos);
        if (!match.Success && startPos > 0)
        {
            match = rx.Match(text, 0);
        }

        if (match.Success)
        {
            WikiEditor.Select(match.Index, match.Length);
            var loc = WikiEditor.Document.GetLocation(match.Index);
            WikiEditor.ScrollTo(loc.Line, loc.Column);
        }
    }

    private void FindPrev_Click(object sender, RoutedEventArgs e)
    {
        var rx = BuildFindRegex();
        if (rx is null) return;
        var matches = rx.Matches(WikiEditor.Text).Cast<Match>().ToList();
        if (matches.Count == 0) return;

        var cur = WikiEditor.SelectionStart;
        var prev = matches.LastOrDefault(m => m.Index < cur) ?? matches[^1];
        WikiEditor.Select(prev.Index, prev.Length);
        var loc = WikiEditor.Document.GetLocation(prev.Index);
        WikiEditor.ScrollTo(loc.Line, loc.Column);
    }

    private void ReplaceCurrent_Click(object sender, RoutedEventArgs e)
    {
        var rx = BuildFindRegex();
        if (rx is null) return;
        if (WikiEditor.SelectionLength > 0 && rx.IsMatch(WikiEditor.SelectedText))
        {
            var rep = FindRegexCheck.IsChecked == true
                ? rx.Replace(WikiEditor.SelectedText, ReplaceBox.Text, 1)
                : ReplaceBox.Text;
            WikiEditor.Document.Replace(WikiEditor.SelectionStart, WikiEditor.SelectionLength, rep);
        }
        FindNext_Click(sender, e);
        UpdateFindMatchesCount();
    }

    private void ReplaceAll_Click(object sender, RoutedEventArgs e)
    {
        var rx = BuildFindRegex();
        if (rx is null) return;
        var matches = rx.Matches(WikiEditor.Text);
        if (matches.Count == 0) return;

        var newText = rx.Replace(WikiEditor.Text, ReplaceBox.Text);
        WikiEditor.Document.Text = newText;
        SetStatusMessage(Loc.Format("Find_ReplacedCount", matches.Count));
        UpdateFindMatchesCount();
    }

    // --- Rich Dialogs ---

    private void OpenTableEditor_Click(object sender, RoutedEventArgs e)
    {
        var hasExisting = WikiTableModel.TryFindTableAtOffset(
            WikiEditor.Text,
            WikiEditor.CaretOffset,
            out var startOffset,
            out var length,
            out var existingModel);

        var win = new TableEditorWindow(hasExisting ? existingModel : null, hasExisting)
        {
            Owner = this
        };

        if (win.ShowDialog() == true && !string.IsNullOrEmpty(win.ResultWikitext))
        {
            if (hasExisting)
            {
                WikiEditor.Document.Replace(startOffset, length, win.ResultWikitext);
            }
            else
            {
                InsertAtCursor("\n" + win.ResultWikitext + "\n");
            }
        }
    }

    private void OpenTemplateHelper_Click(object sender, RoutedEventArgs e)
    {
        var hasExisting = TemplateParser.TryFindTemplateAtOffset(
            WikiEditor.Text,
            WikiEditor.CaretOffset,
            out var startOffset,
            out var length,
            out var existingModel);

        var win = new TemplateHelperWindow(hasExisting ? existingModel : null, RefreshSnippetsList)
        {
            Owner = this
        };

        if (win.ShowDialog() == true && !string.IsNullOrEmpty(win.ResultWikitext))
        {
            if (hasExisting)
            {
                WikiEditor.Document.Replace(startOffset, length, win.ResultWikitext);
            }
            else
            {
                InsertAtCursor(win.ResultWikitext);
            }
        }
    }

    private void OpenPageTemplates_Click(object sender, RoutedEventArgs e) => LaunchPageTemplatesInspector(initialModeTab: 0);
    private void OpenRemotePageTemplates_Click(object sender, RoutedEventArgs e) => LaunchPageTemplatesInspector(initialModeTab: 1);

    private void LaunchPageTemplatesInspector(int initialModeTab)
    {
        var suggestedTitle = _activeTab?.RemotePageTitle
            ?? (_activeTab?.FilePath is { } fp ? Path.GetFileNameWithoutExtension(fp) : null);

        var win = new PageTemplatesWindow(
            WikiEditor.Text,
            suggestedTitle,
            _connectedProfile,
            RefreshSnippetsList,
            initialModeTab)
        {
            Owner = this
        };

        if (win.ShowDialog() == true)
        {
            if (win.JumpTarget is { } jump)
            {
                JumpToTemplateUsage(jump);
            }
            else if (win.LocalReplacement is { } rep)
            {
                WikiEditor.Document.Replace(rep.StartOffset, rep.Length, rep.Replacement);
            }
            else if (!string.IsNullOrEmpty(win.WikitextToInsertAtCursor))
            {
                InsertAtCursor(win.WikitextToInsertAtCursor);
            }
            else if (win.TemplateSourceTabToOpen is { } srcTab)
            {
                var tab = new DocumentTabItem(srcTab.SourceWikitext)
                {
                    RemoteProfileId = srcTab.Profile.Id,
                    RemotePageTitle = srcTab.Title,
                    IsDirty = false
                };
                AddAndSelectTab(tab);
            }
        }
    }

    private void OpenImportDialog_Click(object sender, RoutedEventArgs e)
    {
        var win = new ImportConvertWindow { Owner = this };
        if (win.ShowDialog() == true && !string.IsNullOrEmpty(win.ConvertedWikitext))
        {
            if (win.OpenInNewTab)
            {
                var tab = new DocumentTabItem(win.ConvertedWikitext)
                {
                    CustomTitle = string.IsNullOrWhiteSpace(win.SourceName) ? "Imported.wiki" : win.SourceName + ".wiki",
                    IsDirty = true
                };
                AddAndSelectTab(tab);
            }
            else
            {
                InsertAtCursor(win.ConvertedWikitext);
            }
        }
    }

    private void OpenWikiSync_Click(object sender, RoutedEventArgs e) => LaunchWikiSyncDialog(initialTabIndex: 0);
    private void OpenWikiPull_Click(object sender, RoutedEventArgs e) => LaunchWikiSyncDialog(initialTabIndex: 0);
    private void OpenWikiPush_Click(object sender, RoutedEventArgs e) => LaunchWikiSyncDialog(initialTabIndex: 1);

    private void LaunchWikiSyncDialog(int initialTabIndex)
    {
        var win = new WikiSyncWindow(_activeTab, _connectedWikiClient, _connectedProfile, initialTabIndex)
        {
            Owner = this
        };

        win.ShowDialog();
        _connectedWikiClient = win.ActiveClient;
        _connectedProfile = win.ActiveProfile;
        UpdateWikiStatusBadge();

        if (win.PulledPage is { } pulled && win.ActiveProfile is { } prof)
        {
            var tab = new DocumentTabItem(pulled.Content)
            {
                RemoteProfileId = prof.Id,
                RemotePageTitle = pulled.Title,
                BaseTimestamp = pulled.BaseTimestamp,
                RevisionId = pulled.RevisionId,
                IsDirty = false
            };
            AddAndSelectTab(tab);
            SetStatusMessage(Loc.Format("Wiki_PullSuccess", pulled.Title, pulled.RevisionId, pulled.Content.Length));
        }
        else if (win.PublishedResult is { Success: true } pub && _activeTab is not null)
        {
            _activeTab.RemotePageTitle = pub.Title;
            _activeTab.BaseTimestamp = pub.NewTimestamp;
            _activeTab.RevisionId = pub.NewRevisionId;
            _activeTab.IsDirty = false;
            SetStatusMessage(Loc.Format("Wiki_PushSuccess", pub.Title, pub.NewRevisionId));
        }
    }

    // --- View, Theme, Zoom & Language ---

    private void ViewSplit_Click(object sender, RoutedEventArgs e)
    {
        EditorPaneCol.Width = new GridLength(1, GridUnitType.Star);
        SplitHandleCol.Width = new GridLength(5);
        PreviewPaneCol.Width = new GridLength(1, GridUnitType.Star);
    }

    private void ViewEditorOnly_Click(object sender, RoutedEventArgs e)
    {
        EditorPaneCol.Width = new GridLength(1, GridUnitType.Star);
        SplitHandleCol.Width = new GridLength(0);
        PreviewPaneCol.Width = new GridLength(0);
    }

    private void ViewPreviewOnly_Click(object sender, RoutedEventArgs e)
    {
        EditorPaneCol.Width = new GridLength(0);
        SplitHandleCol.Width = new GridLength(0);
        PreviewPaneCol.Width = new GridLength(1, GridUnitType.Star);
    }

    private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
    {
        SidebarCol.Width = SidebarCol.Width.Value > 0 ? new GridLength(0) : new GridLength(255);
    }

    private void ToggleWordWrap_Click(object sender, RoutedEventArgs e)
    {
        App.Settings.WordWrap = MenuWordWrap.IsChecked;
        WikiEditor.WordWrap = App.Settings.WordWrap;
    }

    private void ToggleSyncScroll_Click(object sender, RoutedEventArgs e)
    {
        App.Settings.SyncScroll = MenuSyncScroll.IsChecked;
    }

    private async void ToggleServerPreview_Click(object sender, RoutedEventArgs e)
    {
        App.Settings.UseServerPreview = MenuServerPreview.IsChecked;
        await RenderPreviewAsync();
    }

    private async void ToggleTheme_Click(object sender, RoutedEventArgs e)
    {
        var nextDark = !ThemeManager.IsDark;
        App.Settings.DarkTheme = nextDark;
        MenuDarkTheme.IsChecked = nextDark;
        ThemeManager.ApplyTheme(nextDark);
        ApplyEditorHighlighting();
        await RenderPreviewAsync();
    }

    private void ApplyEditorHighlighting()
    {
        WikiEditor.SyntaxHighlighting = MediaWikiHighlighting.Create(ThemeManager.IsDark);
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e)
    {
        WikiEditor.FontSize = Math.Min(32, WikiEditor.FontSize + 1);
        App.Settings.EditorFontSize = WikiEditor.FontSize;
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        WikiEditor.FontSize = Math.Max(9, WikiEditor.FontSize - 1);
        App.Settings.EditorFontSize = WikiEditor.FontSize;
    }

    private void ZoomReset_Click(object sender, RoutedEventArgs e)
    {
        WikiEditor.FontSize = 14;
        App.Settings.EditorFontSize = 14;
    }

    private void SwitchLangEn_Click(object sender, RoutedEventArgs e) => SetLanguage(AppLanguage.En);
    private void SwitchLangZh_Click(object sender, RoutedEventArgs e) => SetLanguage(AppLanguage.ZhCn);
    private void SwitchLangJa_Click(object sender, RoutedEventArgs e) => SetLanguage(AppLanguage.Ja);

    private void SetLanguage(AppLanguage lang)
    {
        var prevSample = Loc["Welcome_SampleWikitext"];
        Loc.CurrentLanguage = lang;
        App.Settings.LanguageCode = lang.ToCode();
        App.Settings.Save();

        // If user hasn't modified the sample welcome tab, localize it live too!
        if (_activeTab is { IsDirty: false, FilePath: null, RemotePageTitle: null } &&
            _activeTab.Document.Text == prevSample)
        {
            _activeTab.SuppressDirtyTracking = true;
            _activeTab.Document.Text = Loc["Welcome_SampleWikitext"];
            _activeTab.SuppressDirtyTracking = false;
        }
    }

    private async void OnLanguageChanged(object? sender, AppLanguage e)
    {
        UpdateLanguageMenuChecks();
        foreach (var t in _tabs)
        {
            t.NotifyHeaderChanged();
        }
        UpdateWikiStatusBadge();
        UpdateStatusBar();
        UpdateFindMatchesCount();
        await RenderPreviewAsync();
    }

    private void UpdateLanguageMenuChecks()
    {
        MenuLangEn.IsChecked = Loc.CurrentLanguage == AppLanguage.En;
        MenuLangZh.IsChecked = Loc.CurrentLanguage == AppLanguage.ZhCn;
        MenuLangJa.IsChecked = Loc.CurrentLanguage == AppLanguage.Ja;
    }

    private void LoadSampleGuide_Click(object sender, RoutedEventArgs e)
    {
        var sample = new DocumentTabItem(Loc["Welcome_SampleWikitext"])
        {
            CustomTitle = "SampleGuide.wiki",
            IsDirty = false
        };
        AddAndSelectTab(sample);
    }

    private void ShowShortcuts_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this, Loc["Dlg_ShortcutsBody"], Loc["Dlg_ShortcutsTitle"], MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ShowAbout_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this, Loc["Dlg_AboutBody"], Loc["Dlg_AboutTitle"], MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    private void UpdateStatusBar()
    {
        var caret = WikiEditor.TextArea.Caret;
        StatusCaretText.Text = Loc.Format("Status_LnCol", caret.Line, caret.Column);

        var text = WikiEditor.Text;
        var words = string.IsNullOrWhiteSpace(text)
            ? 0
            : Regex.Matches(text, @"[\p{L}\p{N}]+").Count;
        StatusStatsText.Text = Loc.Format("Status_Stats", text.Length, words, WikiEditor.LineCount);
    }

    private void UpdateWikiStatusBadge()
    {
        StatusWikiText.Text = _connectedProfile is not null
            ? Loc.Format("Status_ConnectedTo", _connectedProfile.Name)
            : Loc["Status_Offline"];
    }

    private void SetStatusMessage(string msg)
    {
        StatusMessageText.Text = msg;
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        foreach (var tab in _tabs.ToList())
        {
            if (tab.IsDirty && !CloseTab(tab))
            {
                e.Cancel = true;
                return;
            }
        }

        _connectedWikiClient?.Dispose();
    }
}
