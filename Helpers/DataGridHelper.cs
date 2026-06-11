using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using WpfResxTranslator.Converters;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Helpers;

/// <summary>
/// 共享的 DataGrid 列构建与单元格样式工具，消除 Step1/Step2/Step3 的重复代码。
/// </summary>
public static class DataGridHelper
{
    // ── 共享颜色画刷 ──
    public static readonly SolidColorBrush ProjectBg       = new(Color.FromRgb(0xF0, 0xF0, 0xF0));
    public static readonly SolidColorBrush ProjectBgAlt    = new(Color.FromRgb(0xE5, 0xE5, 0xE5));
    public static readonly SolidColorBrush KeyBg           = new(Color.FromRgb(0xE8, 0xF4, 0xFD));
    public static readonly SolidColorBrush KeyBgAlt        = new(Color.FromRgb(0xDA, 0xEC, 0xFA));
    public static readonly SolidColorBrush CommentBg       = new(Color.FromRgb(0xFF, 0xFD, 0xE7));
    public static readonly SolidColorBrush CommentBgAlt    = new(Color.FromRgb(0xFC, 0xF8, 0xD5));
    public static readonly SolidColorBrush DefaultBg       = Brushes.White;
    public static readonly SolidColorBrush DefaultBgAlt    = new(Color.FromRgb(0xF5, 0xF5, 0xF5));
    public static readonly SolidColorBrush FailedBg        = new(Color.FromRgb(0xFF, 0xF0, 0xF0));
    public static readonly SolidColorBrush FailedBorder    = new(Color.FromRgb(0xD1, 0x34, 0x38));
    public static readonly SolidColorBrush TranslatedBorder = new(Color.FromRgb(0x00, 0x78, 0xD4));
    public static readonly SolidColorBrush EditedBorder    = new(Color.FromRgb(0x10, 0x7C, 0x10));
    public static readonly SolidColorBrush PrimaryBrush    = new(Color.FromRgb(0x00, 0x78, 0xD4));
    public static readonly SolidColorBrush HoverBrush      = new(Color.FromRgb(0xB8, 0xD8, 0xF0));
    public static readonly SolidColorBrush SelectedBrush   = new(Color.FromRgb(0x00, 0x78, 0xD4));
    public static readonly SolidColorBrush SelectedTextFg  = Brushes.White;
    public static readonly SolidColorBrush MutedTextFg     = new(Color.FromRgb(0x99, 0x99, 0x99));
    public static readonly SolidColorBrush TranslatedBg    = Color.FromArgb(20, 0, 120, 212).ToBrush();
    public static readonly SolidColorBrush TranslatedBgAlt = Color.FromArgb(20, 0, 120, 212).ToBrush();
    public static readonly SolidColorBrush IndexBg         = new(Color.FromRgb(0xF8, 0xF8, 0xF8));
    public static readonly SolidColorBrush IndexBgAlt      = new(Color.FromRgb(0xF0, 0xF0, 0xF0));

    public static readonly FontFamily MonoFont = new("Cascadia Code, Consolas");

    /// <summary>
    /// 构建标准列集合并添加到 DataGrid。
    /// </summary>
    public static void BuildColumns(DataGrid grid, IEnumerable<string> columnNames, ColumnBuildOptions? options = null,
        Action<string>? onApplyFirstRow = null)
    {
        options ??= ColumnBuildOptions.Default;
        grid.Columns.Clear();

        // # 序号列
        if (options.ShowRowIndex)
        {
            var indexHeader = CreateIndexHeader();
            grid.Columns.Add(new DataGridTextColumn
            {
                HeaderTemplate = indexHeader,
                IsReadOnly = true,
                Width = new DataGridLength(46),
                CanUserSort = false,
                // 不绑定，由 LoadingRow 手动设置
            });
        }

        // Project / File 列
        grid.Columns.Add(MakeCol("Project", new Binding("Project"), 100, false, ProjectBg, ProjectBgAlt, null, options,
            onApplyFirstRow != null ? CreateApplyFirstRowHeader("Project", onApplyFirstRow) : null));
        grid.Columns.Add(MakeCol("File",    new Binding("File"),    120, false, ProjectBg, ProjectBgAlt, null, options,
            onApplyFirstRow != null ? CreateApplyFirstRowHeader("File", onApplyFirstRow) : null));

        // Key 列
        grid.Columns.Add(MakeCol("Key", new Binding("Key"), 140, true, KeyBg, KeyBgAlt, MonoFont, options));

        // zh-CN 列
        var zhBinding = new Binding("ZhCN");
        if (options.UpdateSourceTrigger)
            zhBinding.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
        grid.Columns.Add(MakeCol("zh-CN", zhBinding, 180, options.FixedColumnsReadOnly, null, null, MonoFont, options));

        grid.FrozenColumnCount = 4;

        // 动态翻译/备注列
        foreach (var colName in columnNames)
        {
            if (colName is "Project" or "File" or "Key" or "zh-CN") continue;

            var isComment = colName.StartsWith("Comment.");
            var isTranslation = !isComment && colName.StartsWith(".");
            var langCode = isComment ? colName.Substring(8) : isTranslation ? colName.Substring(1) : colName;

            var binding = isComment
                ? new Binding($"Comments[{langCode}]")
                : isTranslation
                    ? new Binding($"Translations[{langCode}]")
                    : new Binding(colName);

            if (options.UpdateSourceTrigger)
                binding.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;

            var bg = isComment ? CommentBg : (SolidColorBrush?)null;
            var bgAlt = isComment ? CommentBgAlt : (SolidColorBrush?)null;
            var font = isTranslation ? MonoFont : null;

            // check if this lang has failed state (for border logic only, bg handled by CellStyle)
            grid.Columns.Add(MakeCol(colName, binding, 140, false, bg, bgAlt, font, options));
        }
    }

    /// <summary>创建 # 列头模板（居中对齐标题）</summary>
    private static DataTemplate CreateIndexHeader()
    {
        var tb = new FrameworkElementFactory(typeof(TextBlock));
        tb.SetValue(TextBlock.TextProperty, "#");
        tb.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        tb.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        return new DataTemplate { VisualTree = tb };
    }

    /// <summary>创建列头模板：列名 + ▼ 一键应用按钮</summary>
    private static DataTemplate CreateApplyFirstRowHeader(string colName, Action<string> onApplyFirstRow)
    {
        var tbFactory = new FrameworkElementFactory(typeof(TextBlock));
        tbFactory.SetValue(TextBlock.TextProperty, "▼");
        tbFactory.SetValue(TextBlock.FontSizeProperty, 8.0);
        tbFactory.SetValue(TextBlock.ForegroundProperty, Brushes.White);
        tbFactory.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        tbFactory.SetValue(TextBlock.MarginProperty, new Thickness(6, 0, 0, 0));
        tbFactory.SetValue(TextBlock.CursorProperty, System.Windows.Input.Cursors.Hand);
        tbFactory.SetValue(TextBlock.ToolTipProperty, $"将首行值应用到所有行的 {colName} 列");

        var btnFactory = new FrameworkElementFactory(typeof(Border));
        btnFactory.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        btnFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(2));
        btnFactory.SetValue(Border.PaddingProperty, new Thickness(2));
        btnFactory.AppendChild(tbFactory);
        btnFactory.AddHandler(UIElement.MouseLeftButtonDownEvent, new System.Windows.Input.MouseButtonEventHandler((s, e) =>
        {
            onApplyFirstRow(colName);
            e.Handled = true;
        }));

        var spFactory = new FrameworkElementFactory(typeof(StackPanel));
        spFactory.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

        var headerFactory = new FrameworkElementFactory(typeof(TextBlock));
        headerFactory.SetValue(TextBlock.TextProperty, colName);
        headerFactory.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        spFactory.AppendChild(headerFactory);
        spFactory.AppendChild(btnFactory);

        return new DataTemplate { VisualTree = spFactory };
    }

    /// <summary>
    /// 创建一个标准的 DataGridTextColumn，含隔行变色 CellStyle。
    /// </summary>
    private static DataGridTextColumn MakeCol(string header, Binding binding, double minWidth,
        bool readOnly, SolidColorBrush? bg, SolidColorBrush? bgAlt, FontFamily? font, ColumnBuildOptions options,
        DataTemplate? headerTemplate = null)
    {
        var col = new DataGridTextColumn
        {
            Header = headerTemplate != null ? null : header,
            HeaderTemplate = headerTemplate,
            IsReadOnly = readOnly,
            MinWidth = minWidth,
            Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            Binding = binding,
            CanUserSort = true,
        };

        // ── CellStyle: 含隔行底色 + 悬停/选中覆盖 ──
        var cellStyle = new Style(typeof(DataGridCell));

        // 奇数行（AlternationIndex=0）用主色，偶数行（=1）用交替色；默认设为交替色
        var odd = bg ?? DefaultBg;
        var even = bgAlt ?? DefaultBgAlt;
        cellStyle.Setters.Add(new Setter(DataGridCell.BackgroundProperty, even));

        // DataTrigger: AlternationIndex=0 → 主色
        var altTrigger = new DataTrigger
        {
            Binding = new Binding("(ItemsControl.AlternationIndex)")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(DataGridRow), 1)
            },
            Value = 0
        };
        altTrigger.Setters.Add(new Setter(DataGridCell.BackgroundProperty, odd));
        cellStyle.Triggers.Add(altTrigger);

        // 选中高亮（背景蓝 + 白字）
        var selTrigger = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
        selTrigger.Setters.Add(new Setter(DataGridCell.BackgroundProperty, SelectedBrush));
        selTrigger.Setters.Add(new Setter(DataGridCell.ForegroundProperty, SelectedTextFg));
        cellStyle.Triggers.Add(selTrigger);

        // 鼠标悬停由行级事件驱动（RefreshRowCells），不使用Cell级触发器以实现整行变色

        col.CellStyle = cellStyle;

        // ElementStyle
        var elemStyle = new Style(typeof(TextBlock));
        if (font != null)
            elemStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, font));
        elemStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
        if (options.TextWrap)
            elemStyle.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
        col.ElementStyle = elemStyle;

        return col;
    }

    // ── Visual Tree 辅助 ──

    /// <summary>获取 DataGridRow 中指定列索引的 DataGridCell。</summary>
    public static DataGridCell? GetCell(DataGridRow row, int columnIndex, int columnCount)
    {
        if (columnIndex < 0 || columnIndex >= columnCount) return null;
        var presenter = FindVisualChild<DataGridCellsPresenter>(row);
        if (presenter == null) return null;
        return presenter.ItemContainerGenerator.ContainerFromIndex(columnIndex) as DataGridCell;
    }

    /// <summary>递归查找指定类型的子元素。</summary>
    public static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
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

    // ── 单元格状态装饰 ──

    /// <summary>
    /// 对行内所有单元格根据行状态重新设置背景/前景（事件驱动刷新）。
    /// CellStyle 已处理普通隔行色，这里仅覆盖需要特殊处理的场景。
    /// </summary>
    public static void RefreshRowCells(DataGridRow row, DataGrid grid,
        ResxRow resxRow, bool isSelected, bool isMouseOver, int displayIndex)
    {
        for (int i = 0; i < grid.Columns.Count; i++)
        {
            var column = grid.Columns[i];
            var cell = GetCell(row, i, grid.Columns.Count);
            if (cell == null) continue;

            var header = column.Header is string s ? s : column.Header?.ToString() ?? "";

            // ── 选中状态：整行蓝底白字 ──
            if (isSelected)
            {
                cell.Background = SelectedBrush;
                cell.Foreground = SelectedTextFg;
                // 恢复边框
                if (!header.StartsWith("."))
                {
                    cell.ClearValue(DataGridCell.BorderBrushProperty);
                    cell.ClearValue(DataGridCell.BorderThicknessProperty);
                }
            }
            // ── 悬停状态：整行高亮 ──
            else if (isMouseOver)
            {
                cell.Background = HoverBrush;
                cell.ClearValue(DataGridCell.ForegroundProperty);
                // 失败翻译列保留红边框
                if (header.StartsWith("."))
                {
                    var langCode = header.Substring(1);
                    if (resxRow.Failed.Contains(langCode))
                    {
                        cell.BorderBrush = FailedBorder;
                        cell.BorderThickness = new Thickness(1);
                    }
                    else
                    {
                        cell.ClearValue(DataGridCell.BorderBrushProperty);
                        cell.ClearValue(DataGridCell.BorderThicknessProperty);
                    }
                }
                else
                {
                    cell.ClearValue(DataGridCell.BorderBrushProperty);
                    cell.ClearValue(DataGridCell.BorderThicknessProperty);
                }
            }
            // ── 正常状态：恢复 CellStyle 默认 ──
            else
            {
                // # 列：设置序号文本
                if (header == "#" || (column.HeaderTemplate != null && i == 0))
                {
                    if (cell.Content is TextBlock tb)
                    {
                        tb.Text = displayIndex.ToString();
                        tb.HorizontalAlignment = HorizontalAlignment.Center;
                        tb.FontSize = 12;
                        tb.Foreground = MutedTextFg;
                    }
                    cell.Background = displayIndex % 2 == 1 ? IndexBg : IndexBgAlt;
                }
                // 失败翻译列：红底 + 红边框
                else if (header.StartsWith("."))
                {
                    var langCode = header.Substring(1);
                    if (resxRow.Failed.Contains(langCode))
                    {
                        cell.Background = FailedBg;
                        cell.Foreground = Brushes.Black;
                        cell.BorderBrush = FailedBorder;
                        cell.BorderThickness = new Thickness(1);
                    }
                    else
                    {
                        cell.ClearValue(DataGridCell.BackgroundProperty);
                        cell.ClearValue(DataGridCell.ForegroundProperty);
                        cell.ClearValue(DataGridCell.BorderBrushProperty);
                        cell.ClearValue(DataGridCell.BorderThicknessProperty);
                    }
                }
                else
                {
                    // 恢复 CellStyle 默认隔行色
                    cell.ClearValue(DataGridCell.BackgroundProperty);
                    cell.ClearValue(DataGridCell.ForegroundProperty);
                    cell.ClearValue(DataGridCell.BorderBrushProperty);
                    cell.ClearValue(DataGridCell.BorderThicknessProperty);
                }
            }
        }
    }

    /// <summary>Step3 风格的翻译状态边框装饰。</summary>
    public static void ApplyCellStateDecoration(DataGridCell cell, ResxRow row, string langCode)
    {
        if (row.Failed.Contains(langCode))
        {
            cell.Background = FailedBg;
            cell.BorderBrush = FailedBorder;
            cell.BorderThickness = new Thickness(1);
        }
        else if (row.Edited.Contains(langCode))
        {
            cell.BorderBrush = EditedBorder;
            cell.BorderThickness = new Thickness(2, 2, 0, 0);
        }
        else if (row.Translated.Contains(langCode))
        {
            cell.BorderBrush = TranslatedBorder;
            cell.BorderThickness = new Thickness(0, 0, 2, 2);
        }
    }
}

/// <summary>
/// DataGrid 列构建选项。
/// </summary>
public class ColumnBuildOptions
{
    /// <summary>是否显示行号列（Step1 专用）。</summary>
    public bool ShowRowIndex { get; set; }

    /// <summary>动态列是否绑定 UpdateSourceTrigger=PropertyChanged。</summary>
    public bool UpdateSourceTrigger { get; set; }

    /// <summary>固定列（Project/File/Key/zh-CN）是否只读。</summary>
    public bool FixedColumnsReadOnly { get; set; } = true;

    /// <summary>文本自动换行。</summary>
    public bool TextWrap { get; set; }

    /// <summary>默认选项。</summary>
    public static ColumnBuildOptions Default => new();
}

/// <summary>Color 扩展方法。</summary>
internal static class ColorExtensions
{
    public static SolidColorBrush ToBrush(this Color color) => new(color);
}
