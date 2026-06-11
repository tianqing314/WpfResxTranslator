using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using WpfResxTranslator.Models;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

/// <summary>
/// Step3Panel — 编辑预览与导出
/// </summary>
public partial class Step3Panel : UserControl
{
    private readonly Step3ViewModel _vm;
    private static readonly SolidColorBrush LabelBrush = new(Color.FromRgb(0x66, 0x66, 0x66));
    private static readonly SolidColorBrush ValueBrush = new(Color.FromRgb(0x1A, 0x1A, 0x1A));
    private static readonly SolidColorBrush GreenBrush = new(Color.FromRgb(0x10, 0x7C, 0x10));
    private static readonly SolidColorBrush ProjectBg  = new(Color.FromRgb(0xF0, 0xF0, 0xF0));
    private static readonly SolidColorBrush KeyBg      = new(Color.FromRgb(0xE8, 0xF4, 0xFD));
    private static readonly SolidColorBrush CommentBg  = new(Color.FromRgb(0xFF, 0xFD, 0xE7));
    private static readonly SolidColorBrush FailedBg   = new(Color.FromRgb(0xFF, 0xF0, 0xF0));
    private static readonly SolidColorBrush FailedBorder = new(Color.FromRgb(0xD1, 0x34, 0x38));
    private static readonly SolidColorBrush TranslatedBorder = new(Color.FromRgb(0x00, 0x78, 0xD4));
    private static readonly SolidColorBrush EditedBorder     = new(Color.FromRgb(0x10, 0x7C, 0x10));
    private static readonly FontFamily MonoFont        = new("Cascadia Code, Consolas");

    public Step3Panel(Step3ViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;

        Loaded += OnLoaded;
        IsVisibleChanged += OnIsVisibleChanged;
        _vm.PropertyChanged += OnVmPropertyChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        BuildDataGridColumns();
        UpdateStatsText();
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            BuildDataGridColumns();
            UpdateStatsText();
        }
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Step3ViewModel.TotalRows) ||
            e.PropertyName == nameof(Step3ViewModel.TranslatedCount))
        {
            UpdateStatsText();
        }
    }

    private void UpdateStatsText()
    {
        StatsText.Inlines.Clear();
        StatsText.Inlines.Add(new Run("共 ") { FontSize = 12, Foreground = LabelBrush });
        StatsText.Inlines.Add(new Run(_vm.TotalRows.ToString())
        {
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            Foreground = ValueBrush
        });
        StatsText.Inlines.Add(new Run(" 条 | 已翻译: ") { FontSize = 12, Foreground = LabelBrush });
        StatsText.Inlines.Add(new Run(_vm.TranslatedCount.ToString())
        {
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            Foreground = GreenBrush
        });
    }

    // ─── 行加载：Cell 状态边框装饰（已翻译/已编辑/失败）───

    private void OnLoadingRow(object sender, DataGridRowEventArgs e)
    {
        e.Row.Loaded += OnRowLoaded;
    }

    private void OnUnloadingRow(object sender, DataGridRowEventArgs e)
    {
        e.Row.Loaded -= OnRowLoaded;
    }

    private void OnRowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not DataGridRow row || row.DataContext is not ResxRow resxRow) return;
        for (int i = 0; i < DataGrid.Columns.Count; i++)
        {
            var column = DataGrid.Columns[i];
            if (column.Header is not string header) continue;
            if (!header.StartsWith(".") || header.StartsWith("Comment.")) continue;

            var cell = GetCell(row, i);
            if (cell == null) continue;
            ApplyCellStateDecoration(cell, resxRow, header.Substring(1));
        }
    }

    private DataGridCell? GetCell(DataGridRow row, int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= DataGrid.Columns.Count) return null;
        var presenter = FindVisualChild<DataGridCellsPresenter>(row);
        if (presenter == null) return null;
        return presenter.ItemContainerGenerator.ContainerFromIndex(columnIndex) as DataGridCell;
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T result) return result;
            var found = FindVisualChild<T>(child);
            if (found != null) return found;
        }
        return null;
    }

    private static void ApplyCellStateDecoration(DataGridCell cell, ResxRow row, string langCode)
    {
        if (row.Failed.Contains(langCode))
        {
            cell.Background = FailedBg;
            cell.BorderBrush = FailedBorder;
            cell.BorderThickness = new Thickness(1);
        }
        else if (row.Edited.Contains(langCode))
        {
            // 已编辑：绿色左上角边框
            cell.BorderBrush = EditedBorder;
            cell.BorderThickness = new Thickness(2, 2, 0, 0);
        }
        else if (row.Translated.Contains(langCode))
        {
            // 已翻译：蓝色右下角边框
            cell.BorderBrush = TranslatedBorder;
            cell.BorderThickness = new Thickness(0, 0, 2, 2);
        }
    }

    // ─── 右键菜单：编辑 / 清空 / 标记已校对 / 查看原文 ───

    private (ResxRow row, string colHeader, bool isLang)? GetCurrentCellInfo()
    {
        var cell = DataGrid.CurrentCell;
        if (cell.Item is not ResxRow row || cell.Column?.Header is not string header)
            return null;
        bool isLang = header.StartsWith(".") || header.StartsWith("Comment.");
        return (row, header, isLang);
    }

    private void OnCtxEdit(object sender, RoutedEventArgs e)
    {
        var info = GetCurrentCellInfo();
        if (info == null) return;
        if (DataGrid.CurrentCell.Column?.IsReadOnly == true)
        {
            System.Windows.MessageBox.Show("该列只读，无法编辑", "提示");
            return;
        }
        DataGrid.BeginEdit();
    }

    private void OnCtxClear(object sender, RoutedEventArgs e)
    {
        var info = GetCurrentCellInfo();
        if (info == null || !info.Value.isLang) return;
        var (row, header, _) = info.Value;
        if (header.StartsWith("Comment."))
        {
            row.SetComment(header.Substring(8), string.Empty);
        }
        else
        {
            var lang = header.Substring(1);
            row.SetTranslation(lang, string.Empty);
            row.Translated.Remove(lang);
            row.Edited.Remove(lang);
            row.Failed.Remove(lang);
        }
        DataGrid.Items.Refresh();
    }

    private void OnCtxMarkReviewed(object sender, RoutedEventArgs e)
    {
        var info = GetCurrentCellInfo();
        if (info == null || !info.Value.isLang) return;
        var (row, header, _) = info.Value;
        if (!header.StartsWith(".")) return;
        var lang = header.Substring(1);
        row.Edited.Add(lang);
        row.Failed.Remove(lang);
        DataGrid.Items.Refresh();
    }

    private void OnCtxViewSource(object sender, RoutedEventArgs e)
    {
        var info = GetCurrentCellInfo();
        if (info == null) return;
        var row = info.Value.row;
        System.Windows.MessageBox.Show(
            $"Key: {row.Key}\n中文 (zh-CN):\n{row.ZhCN}",
            "查看原文");
    }

    private void BuildDataGridColumns()
    {
        DataGrid.Columns.Clear();

        DataGrid.Columns.Add(MakeCol("Project", new Binding("Project"), 110, true,  ProjectBg, null));
        DataGrid.Columns.Add(MakeCol("File",    new Binding("File"),    130, true,  ProjectBg, null));
        DataGrid.Columns.Add(MakeCol("Key",     new Binding("Key"),     160, true,  KeyBg,     MonoFont));
        DataGrid.Columns.Add(MakeCol("zh-CN",   new Binding("ZhCN") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged },
                                     200, true,  null,      MonoFont));

        // 冻结前 4 列
        DataGrid.FrozenColumnCount = 4;

        foreach (var colName in _vm.ColumnNames)
        {
            if (colName is "Project" or "File" or "Key" or "zh-CN")
                continue;

            var isComment = colName.StartsWith("Comment.");
            var isTranslation = !isComment && colName.StartsWith(".");
            var langCode = isComment ? colName.Substring(8) : isTranslation ? colName.Substring(1) : colName;

            Binding binding = isComment
                ? new Binding($"Comments[{langCode}]") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }
                : isTranslation
                    ? new Binding($"Translations[{langCode}]") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }
                    : new Binding(colName) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };

            var bg = isComment ? CommentBg : null;
            var font = isTranslation ? MonoFont : null;
            DataGrid.Columns.Add(MakeCol(colName, binding, 160, false, bg, font));
        }
    }

    private static DataGridTextColumn MakeCol(string header, Binding binding, double minWidth, bool readOnly,
                                              SolidColorBrush? bg, FontFamily? font)
    {
        var col = new DataGridTextColumn
        {
            Header = header,
            IsReadOnly = readOnly,
            MinWidth = minWidth,
            Width = new DataGridLength(1, DataGridLengthUnitType.Auto),
            Binding = binding
        };
        if (bg != null)
        {
            var cellStyle = new Style(typeof(DataGridCell));
            cellStyle.Setters.Add(new Setter(DataGridCell.BackgroundProperty, bg));
            cellStyle.Setters.Add(new Setter(DataGridCell.BorderThicknessProperty, new Thickness(0)));
            col.CellStyle = cellStyle;
        }
        if (font != null)
        {
            var elemStyle = new Style(typeof(TextBlock));
            elemStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, font));
            elemStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
            col.ElementStyle = elemStyle;
        }
        else
        {
            var elemStyle = new Style(typeof(TextBlock));
            elemStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
            col.ElementStyle = elemStyle;
        }
        return col;
    }
}
