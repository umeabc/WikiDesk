using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WikiDesk.Core.Config;
using WikiDesk.Core.Wiki;

namespace WikiDesk.App.Views;

public partial class TemplateHelperWindow : Window
{
    private readonly ObservableCollection<TemplateParamItem> _parameters = [];
    private readonly Action? _onSnippetsUpdated;
    private bool _suppressEvents;

    public string ResultWikitext { get; private set; } = string.Empty;

    public TemplateHelperWindow(TemplateCallModel? existingModel, Action? onSnippetsUpdated = null)
    {
        InitializeComponent();
        _onSnippetsUpdated = onSnippetsUpdated;
        ParamsGrid.ItemsSource = _parameters;

        var presets = TemplateParser.GetPresets();
        PresetCombo.ItemsSource = presets;

        if (existingModel is not null)
        {
            LoadModel(existingModel);
        }
        else if (presets.Count > 0)
        {
            PresetCombo.SelectedIndex = 0;
        }
    }

    private void LoadModel(TemplateCallModel model)
    {
        _suppressEvents = true;
        try
        {
            TemplateNameBox.Text = model.TemplateName;
            BlockFormatCheck.IsChecked = model.BlockFormat;
            AlignEqualsCheck.IsChecked = model.AlignEquals;
            _parameters.Clear();
            foreach (var p in model.Parameters)
            {
                _parameters.Add(new TemplateParamItem
                {
                    Name = p.Name,
                    Value = p.Value,
                    Hint = p.Hint
                });
            }
        }
        finally
        {
            _suppressEvents = false;
        }

        UpdatePreview();
    }

    private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        if (PresetCombo.SelectedItem is TemplateCallModel preset)
        {
            LoadModel(preset);
        }
    }

    private void AddParam_Click(object sender, RoutedEventArgs e)
    {
        CommitGridEdits();
        _parameters.Add(new TemplateParamItem { Name = $"param{_parameters.Count + 1}", Value = "" });
        UpdatePreview();
    }

    private void RemoveParam_Click(object sender, RoutedEventArgs e)
    {
        CommitGridEdits();
        if (ParamsGrid.SelectedItem is TemplateParamItem item)
        {
            _parameters.Remove(item);
            UpdatePreview();
        }
    }

    private void SaveSnippet_Click(object sender, RoutedEventArgs e)
    {
        CommitGridEdits();
        UpdatePreview();
        var name = string.IsNullOrWhiteSpace(TemplateNameBox.Text) ? "Custom Template" : $"{{{{{TemplateNameBox.Text.Trim()}}}}}";
        App.Settings.CustomSnippets.Add(new WikiSnippet
        {
            Name = name,
            Category = "Custom",
            Content = TemplatePreviewBox.Text,
            IsBuiltIn = false
        });
        App.Settings.Save();
        _onSnippetsUpdated?.Invoke();
    }

    private void ParamsGrid_CellEditEnding(object? sender, DataGridCellEditEndingEventArgs e)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Background, UpdatePreview);
    }

    private void Options_Changed(object sender, RoutedEventArgs e)
    {
        if (!_suppressEvents) UpdatePreview();
    }

    private void CommitGridEdits()
    {
        ParamsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        ParamsGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private void UpdatePreview()
    {
        if (TemplatePreviewBox is null) return;
        var model = new TemplateCallModel
        {
            TemplateName = TemplateNameBox.Text.Trim(),
            BlockFormat = BlockFormatCheck.IsChecked == true,
            AlignEquals = AlignEqualsCheck.IsChecked == true,
            Parameters = _parameters.ToList()
        };
        TemplatePreviewBox.Text = model.ToWikitext();
    }

    private void Insert_Click(object sender, RoutedEventArgs e)
    {
        CommitGridEdits();
        UpdatePreview();
        ResultWikitext = TemplatePreviewBox.Text;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
