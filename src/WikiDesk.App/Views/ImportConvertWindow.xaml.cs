using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using WikiDesk.Core.Converters;
using WikiDesk.Core.I18n;
using WikiDesk.Core.Wiki;

namespace WikiDesk.App.Views;

public partial class ImportConvertWindow : Window
{
    private string? _loadedDocxPath;

    public string ConvertedWikitext { get; private set; } = string.Empty;
    public bool OpenInNewTab { get; private set; }
    public string SourceName { get; private set; } = "Imported";

    private static LocalizationService Loc => LocalizationService.Instance;

    public ImportConvertWindow()
    {
        InitializeComponent();

        FormatCombo.ItemsSource = new[]
        {
            Loc["Imp_FormatAuto"],
            Loc["Imp_FormatDocx"],
            Loc["Imp_FormatMarkdown"],
            Loc["Imp_FormatHtml"],
            Loc["Imp_FormatCsvTsv"]
        };
        FormatCombo.SelectedIndex = 0;
    }

    private void BrowseFile_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Supported Documents (*.docx;*.md;*.markdown;*.html;*.htm;*.csv;*.tsv;*.txt)|*.docx;*.md;*.markdown;*.html;*.htm;*.csv;*.tsv;*.txt|All Files (*.*)|*.*"
        };

        if (dlg.ShowDialog(this) != true)
        {
            return;
        }

        SourceName = Path.GetFileNameWithoutExtension(dlg.FileName);
        var ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
        if (ext == ".docx")
        {
            _loadedDocxPath = dlg.FileName;
            FormatCombo.SelectedIndex = 1;
            SourceTextBox.Text = $"[Word OpenXML .docx]\n{dlg.FileName}";
            ResultTextBox.Text = DocxToWikiConverter.ConvertFile(dlg.FileName);
        }
        else
        {
            _loadedDocxPath = null;
            SourceTextBox.Text = File.ReadAllText(dlg.FileName);
            FormatCombo.SelectedIndex = ext switch
            {
                ".md" or ".markdown" => 2,
                ".html" or ".htm" => 3,
                ".csv" or ".tsv" => 4,
                _ => 0
            };
            ConvertNow_Click(sender, e);
        }
    }

    private void LoadClipboard_Click(object sender, RoutedEventArgs e)
    {
        _loadedDocxPath = null;
        SourceName = "Clipboard";

        if (Clipboard.ContainsText(TextDataFormat.Html))
        {
            var html = HtmlToWikiConverter.ExtractClipboardFragment(Clipboard.GetText(TextDataFormat.Html));
            SourceTextBox.Text = html;
            FormatCombo.SelectedIndex = 3;
            ResultTextBox.Text = HtmlToWikiConverter.Convert(html);
        }
        else if (Clipboard.ContainsText())
        {
            var txt = Clipboard.GetText();
            SourceTextBox.Text = txt;
            FormatCombo.SelectedIndex = 0;
            ResultTextBox.Text = SmartClipboardConverter.ConvertClipboardOrText(null, txt);
        }
    }

    private void FormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SourceTextBox is not null && !string.IsNullOrWhiteSpace(SourceTextBox.Text))
        {
            ConvertNow_Click(sender, new RoutedEventArgs());
        }
    }

    private void ConvertNow_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_loadedDocxPath is not null && File.Exists(_loadedDocxPath) && FormatCombo.SelectedIndex == 1)
            {
                ResultTextBox.Text = DocxToWikiConverter.ConvertFile(_loadedDocxPath);
                return;
            }

            var src = SourceTextBox.Text;
            ResultTextBox.Text = FormatCombo.SelectedIndex switch
            {
                2 => MarkdownToWikiConverter.Convert(src),
                3 => HtmlToWikiConverter.Convert(src),
                4 => WikiTableModel.FromDelimitedText(src).ToWikitext(),
                _ => SmartClipboardConverter.ConvertClipboardOrText(
                    src.Contains('<') && src.Contains('>') ? src : null,
                    src)
            };
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Conversion Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpenNewTab_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ResultTextBox.Text) && !string.IsNullOrWhiteSpace(SourceTextBox.Text))
        {
            ConvertNow_Click(sender, e);
        }

        ConvertedWikitext = ResultTextBox.Text;
        OpenInNewTab = true;
        DialogResult = true;
    }

    private void InsertIntoTab_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ResultTextBox.Text) && !string.IsNullOrWhiteSpace(SourceTextBox.Text))
        {
            ConvertNow_Click(sender, e);
        }

        ConvertedWikitext = ResultTextBox.Text;
        OpenInNewTab = false;
        DialogResult = true;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
