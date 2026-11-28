using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WikiDesk.Core.I18n;
using WikiDesk.Core.Wiki;

namespace WikiDesk.App.Views;

public partial class TableEditorWindow : Window
{
    private DataTable _dataTable = new();
    private List<TableColAlign> _colAligns = [];
    private bool _suppressEvents;

    public string ResultWikitext { get; private set; } = string.Empty;

    private static LocalizationService Loc => LocalizationService.Instance;

    public TableEditorWindow(WikiTableModel? initialModel, bool isExistingTable)
    {
        InitializeComponent();

        ModeBannerText.Text = isExistingTable
            ? Loc["Table_DetectedExisting"]
            : Loc["Table_CreatingNew"];

        ColAlignCombo.ItemsSource = new[]
        {
            Loc["Table_AlignAuto"],
            Loc["Table_AlignLeft"],
            Loc["Table_AlignCenter"],
            Loc["Table_AlignRight"]
        };
        ColAlignCombo.SelectedIndex = 0;

        LoadFromModel(initialModel ?? WikiTableModel.CreateDefault(4, 3));
    }

    private void LoadFromModel(WikiTableModel model)
    {
        _suppressEvents = true;
        try
        {
            model.NormalizeShape();
            CaptionBox.Text = model.Caption;
            HeaderRowCheck.IsChecked = model.HasHeaderRow;
            SortableCheck.IsChecked = model.Sortable;
            CollapsibleCheck.IsChecked = model.Collapsible;
            CollapsedCheck.IsChecked = model.Collapsed;
            _colAligns = [.. model.ColumnAlignments];

            _dataTable = new DataTable();
            var cols = Math.Max(1, model.ColumnCount);
            for (var c = 0; c < cols; c++)
            {
                _dataTable.Columns.Add(GetColumnName(c), typeof(string));
            }

            foreach (var row in model.Rows)
            {
                var dr = _dataTable.NewRow();
                for (var c = 0; c < cols; c++)
                {
                    dr[c] = c < row.Count ? row[c] : string.Empty;
                }
                _dataTable.Rows.Add(dr);
            }

            _dataTable.RowChanged += (_, _) => SchedulePreviewRefresh();
            _dataTable.ColumnChanged += (_, _) => SchedulePreviewRefresh();
            CellsGrid.ItemsSource = null;
            CellsGrid.ItemsSource = _dataTable.DefaultView;
        }
        finally
        {
            _suppressEvents = false;
        }

        UpdateWikitextPreview();
    }

    private static string GetColumnName(int index)
    {
        var name = string.Empty;
        var n = index;
        while (n >= 0)
        {
            name = (char)('A' + (n % 26)) + name;
            n = (n / 26) - 1;
        }
        return $"Col {name}";
    }

    private void RebindDataTable()
    {
        // Rename columns cleanly Col A, Col B, ...
        for (var c = 0; c < _dataTable.Columns.Count; c++)
        {
            _dataTable.Columns[c].ColumnName = GetColumnName(c);
        }

        while (_colAligns.Count < _dataTable.Columns.Count) _colAligns.Add(TableColAlign.Auto);
        if (_colAligns.Count > _dataTable.Columns.Count) _colAligns.RemoveRange(_dataTable.Columns.Count, _colAligns.Count - _dataTable.Columns.Count);

        CellsGrid.ItemsSource = null;
        CellsGrid.ItemsSource = _dataTable.DefaultView;
        UpdateWikitextPreview();
    }

    private int GetSelectedRowIndex()
    {
        if (CellsGrid.CurrentCell.Item is DataRowView drv)
        {
            return _dataTable.Rows.IndexOf(drv.Row);
        }
        return _dataTable.Rows.Count - 1;
    }

    private int GetSelectedColIndex()
    {
        if (CellsGrid.CurrentCell.Column is not null)
        {
            return CellsGrid.Columns.IndexOf(CellsGrid.CurrentCell.Column);
        }
        return _dataTable.Columns.Count - 1;
    }

    private void AddRow_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        var dr = _dataTable.NewRow();
        for (var c = 0; c < _dataTable.Columns.Count; c++) dr[c] = string.Empty;
        _dataTable.Rows.Add(dr);
        UpdateWikitextPreview();
    }

    private void InsertRowAbove_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        var idx = Math.Max(0, GetSelectedRowIndex());
        var dr = _dataTable.NewRow();
        for (var c = 0; c < _dataTable.Columns.Count; c++) dr[c] = string.Empty;
        _dataTable.Rows.InsertAt(dr, idx);
        UpdateWikitextPreview();
    }

    private void DeleteRow_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        if (_dataTable.Rows.Count <= 1) return;
        var idx = GetSelectedRowIndex();
        if (idx >= 0 && idx < _dataTable.Rows.Count)
        {
            _dataTable.Rows.RemoveAt(idx);
            UpdateWikitextPreview();
        }
    }

    private void MoveRowUp_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        var idx = GetSelectedRowIndex();
        if (idx <= 0 || idx >= _dataTable.Rows.Count) return;
        SwapRows(idx, idx - 1);
        UpdateWikitextPreview();
    }

    private void MoveRowDown_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        var idx = GetSelectedRowIndex();
        if (idx < 0 || idx >= _dataTable.Rows.Count - 1) return;
        SwapRows(idx, idx + 1);
        UpdateWikitextPreview();
    }

    private void SwapRows(int a, int b)
    {
        var rowA = _dataTable.Rows[a].ItemArray;
        var rowB = _dataTable.Rows[b].ItemArray;
        _dataTable.Rows[a].ItemArray = rowB;
        _dataTable.Rows[b].ItemArray = rowA;
    }

    private void AddCol_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        var col = new DataColumn($"Tmp_{Guid.NewGuid():N}", typeof(string)) { DefaultValue = string.Empty };
        _dataTable.Columns.Add(col);
        foreach (DataRow r in _dataTable.Rows) r[col] = string.Empty;
        _colAligns.Add(TableColAlign.Auto);
        RebindDataTable();
    }

    private void InsertColLeft_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        var idx = Math.Clamp(GetSelectedColIndex(), 0, _dataTable.Columns.Count);
        var col = new DataColumn($"Tmp_{Guid.NewGuid():N}", typeof(string)) { DefaultValue = string.Empty };
        _dataTable.Columns.Add(col);
        col.SetOrdinal(idx);
        foreach (DataRow r in _dataTable.Rows) r[col] = string.Empty;
        _colAligns.Insert(Math.Clamp(idx, 0, _colAligns.Count), TableColAlign.Auto);
        RebindDataTable();
    }

    private void DeleteCol_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        if (_dataTable.Columns.Count <= 1) return;
        var idx = GetSelectedColIndex();
        if (idx >= 0 && idx < _dataTable.Columns.Count)
        {
            _dataTable.Columns.RemoveAt(idx);
            if (idx < _colAligns.Count) _colAligns.RemoveAt(idx);
            RebindDataTable();
        }
    }

    private void CellsGrid_CurrentCellChanged(object? sender, EventArgs e)
    {
        var colIdx = GetSelectedColIndex();
        if (colIdx >= 0 && colIdx < _colAligns.Count)
        {
            _suppressEvents = true;
            ColAlignCombo.SelectedIndex = (int)_colAligns[colIdx];
            _suppressEvents = false;
        }
    }

    private void ColAlignCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents) return;
        var colIdx = GetSelectedColIndex();
        if (colIdx >= 0 && colIdx < _colAligns.Count && ColAlignCombo.SelectedIndex >= 0)
        {
            _colAligns[colIdx] = (TableColAlign)ColAlignCombo.SelectedIndex;
            UpdateWikitextPreview();
        }
    }

    private void PasteFromClipboard_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        if (Clipboard.ContainsText(TextDataFormat.Html))
        {
            var html = WikiDesk.Core.Converters.HtmlToWikiConverter.ExtractClipboardFragment(Clipboard.GetText(TextDataFormat.Html));
            var htmlTable = WikiTableModel.TryFromHtmlTable(html);
            if (htmlTable is not null)
            {
                LoadFromModel(htmlTable);
                return;
            }
        }

        if (Clipboard.ContainsText())
        {
            var parsed = WikiTableModel.FromDelimitedText(Clipboard.GetText());
            LoadFromModel(parsed);
        }
    }

    private void CellsGrid_CellEditEnding(object? sender, DataGridCellEditEndingEventArgs e) => SchedulePreviewRefresh();
    private void Options_Changed(object sender, RoutedEventArgs e)
    {
        if (!_suppressEvents) UpdateWikitextPreview();
    }

    private void SchedulePreviewRefresh()
    {
        if (_suppressEvents) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, UpdateWikitextPreview);
    }

    private void CommitPendingEdits()
    {
        CellsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        CellsGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private WikiTableModel BuildModelFromUi()
    {
        var model = new WikiTableModel
        {
            Caption = CaptionBox.Text.Trim(),
            HasHeaderRow = HeaderRowCheck.IsChecked == true,
            Sortable = SortableCheck.IsChecked == true,
            Collapsible = CollapsibleCheck.IsChecked == true,
            Collapsed = CollapsedCheck.IsChecked == true,
            ColumnAlignments = [.. _colAligns]
        };

        foreach (DataRow dr in _dataTable.Rows)
        {
            var row = new List<string>();
            for (var c = 0; c < _dataTable.Columns.Count; c++)
            {
                row.Add(dr[c]?.ToString() ?? string.Empty);
            }
            model.Rows.Add(row);
        }

        return model;
    }

    private void UpdateWikitextPreview()
    {
        if (WikitextPreviewBox is null) return;
        WikitextPreviewBox.Text = BuildModelFromUi().ToWikitext();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();
        UpdateWikitextPreview();
        ResultWikitext = WikitextPreviewBox.Text;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
