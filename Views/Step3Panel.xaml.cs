using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using WpfResxTranslator.Helpers;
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

            var cell = DataGridHelper.GetCell(row, i, DataGrid.Columns.Count);
            if (cell == null) continue;
            DataGridHelper.ApplyCellStateDecoration(cell, resxRow, header.Substring(1));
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
        DataGridHelper.BuildColumns(DataGrid, _vm.ColumnNames, new ColumnBuildOptions
        {
            UpdateSourceTrigger = true
        });

        // 添加列头右键菜单（筛选）
        ColumnHeaderContextMenuHelper.Attach(
            DataGrid,
            _vm.Rows,
            applyFirstRow: null,
            onFilterApplied: null
        );
    }
}
