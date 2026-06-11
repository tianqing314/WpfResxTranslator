using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Helpers;

/// <summary>
/// 为 DataGrid 列头提供右键上下文菜单：筛选 + 一键应用首行值。
/// </summary>
public static class ColumnHeaderContextMenuHelper
{
    /// <summary>
    /// 为 DataGrid 添加列头右键菜单功能。
    /// </summary>
    /// <param name="grid">目标 DataGrid</param>
    /// <param name="rows">数据行集合</param>
    /// <param name="applyFirstRow">一键应用首行值的回调（列名, 首行值）</param>
    /// <param name="onFilterApplied">筛选应用后的回调（用于刷新行数等）</param>
    public static void Attach(
        DataGrid grid,
        IEnumerable<ResxRow> rows,
        Action<string, string>? applyFirstRow = null,
        Action? onFilterApplied = null)
    {
        var menu = CreateContextMenu(grid, rows, applyFirstRow, onFilterApplied);

        // 监听列头右键
        grid.AddHandler(UIElement.MouseRightButtonDownEvent, new MouseButtonEventHandler((s, e) =>
        {
            var header = GetColumnHeaderAtPoint(grid, e.GetPosition(grid));
            if (header == null) return;

            e.Handled = true;
            menu.Tag = header;
            menu.PlacementTarget = header;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }));
    }

    private static ContextMenu CreateContextMenu(
        DataGrid grid,
        IEnumerable<ResxRow> rows,
        Action<string, string>? applyFirstRow,
        Action? onFilterApplied)
    {
        var menu = new ContextMenu();

        // 筛选：包含...
        var miContains = new MenuItem { Header = "包含..." };
        miContains.Click += (s, e) =>
        {
            if (menu.Tag is not DataGridColumnHeader header) return;
            var colName = header.Column?.Header as string;
            if (colName == null) return;
            ShowFilterInputDialog(colName, FilterType.Contains, grid, rows, onFilterApplied);
        };

        // 筛选：不包含...
        var miNotContains = new MenuItem { Header = "不包含..." };
        miNotContains.Click += (s, e) =>
        {
            if (menu.Tag is not DataGridColumnHeader header) return;
            var colName = header.Column?.Header as string;
            if (colName == null) return;
            ShowFilterInputDialog(colName, FilterType.NotContains, grid, rows, onFilterApplied);
        };

        // 筛选：为空
        var miEmpty = new MenuItem { Header = "为空" };
        miEmpty.Click += (s, e) =>
        {
            if (menu.Tag is not DataGridColumnHeader header) return;
            var colName = header.Column?.Header as string;
            if (colName == null) return;
            ApplyColumnFilter(colName, FilterType.IsEmpty, null, grid, rows, onFilterApplied);
        };

        // 筛选：非空
        var miNotEmpty = new MenuItem { Header = "非空" };
        miNotEmpty.Click += (s, e) =>
        {
            if (menu.Tag is not DataGridColumnHeader header) return;
            var colName = header.Column?.Header as string;
            if (colName == null) return;
            ApplyColumnFilter(colName, FilterType.IsNotEmpty, null, grid, rows, onFilterApplied);
        };

        // 清除筛选
        var miClearFilter = new MenuItem { Header = "清除筛选" };
        miClearFilter.Click += (s, e) =>
        {
            var view = CollectionViewSource.GetDefaultView(grid.ItemsSource);
            if (view != null)
            {
                view.Filter = null;
                view.Refresh();
            }
            onFilterApplied?.Invoke();
        };

        menu.Items.Add(miContains);
        menu.Items.Add(miNotContains);
        menu.Items.Add(miEmpty);
        menu.Items.Add(miNotEmpty);
        menu.Items.Add(new Separator());
        menu.Items.Add(miClearFilter);

        // 一键应用首行值（仅 Project/File 列）
        if (applyFirstRow != null)
        {
            var miApplyFirst = new MenuItem
            {
                Header = "一键应用首行值到全部行",
                Icon = new TextBlock
                {
                    Text = "\u2B07",
                    FontSize = 14,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            miApplyFirst.Click += (s, e) =>
            {
                if (menu.Tag is not DataGridColumnHeader header) return;
                var colName = header.Column?.Header as string;
                if (colName == null) return;
                if (colName != "Project" && colName != "File") return;

                var rowList = rows as List<ResxRow> ?? rows.ToList();
                if (rowList.Count == 0) return;

                var firstVal = colName == "Project" ? rowList[0].Project : rowList[0].File;
                applyFirstRow(colName, firstVal);
            };
            menu.Items.Add(new Separator());
            menu.Items.Add(miApplyFirst);
        }

        return menu;
    }

    private static void ShowFilterInputDialog(
        string colName, FilterType filterType,
        DataGrid grid, IEnumerable<ResxRow> rows, Action? onFilterApplied)
    {
        var dialog = new Window
        {
            Title = $"筛选: {colName}",
            Width = 300,
            Height = 150,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(grid),
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.ToolWindow
        };

        var panel = new StackPanel { Margin = new Thickness(16) };
        var label = new TextBlock
        {
            Text = filterType == FilterType.Contains ? "包含文本:" : "不包含文本:",
            Margin = new Thickness(0, 0, 0, 8)
        };
        var textBox = new TextBox { Margin = new Thickness(0, 0, 0, 16) };
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

        var okBtn = new Button
        {
            Content = "确定",
            Width = 70,
            Margin = new Thickness(0, 0, 8, 0),
            IsDefault = true
        };
        var cancelBtn = new Button
        {
            Content = "取消",
            Width = 70,
            IsCancel = true
        };

        okBtn.Click += (s, e) =>
        {
            dialog.DialogResult = true;
            dialog.Close();
        };

        btnPanel.Children.Add(okBtn);
        btnPanel.Children.Add(cancelBtn);
        panel.Children.Add(label);
        panel.Children.Add(textBox);
        panel.Children.Add(btnPanel);
        dialog.Content = panel;

        if (dialog.ShowDialog() == true)
        {
            ApplyColumnFilter(colName, filterType, textBox.Text, grid, rows, onFilterApplied);
        }
    }

    private static void ApplyColumnFilter(
        string colName, FilterType filterType, string? filterText,
        DataGrid grid, IEnumerable<ResxRow> rows, Action? onFilterApplied)
    {
        var view = CollectionViewSource.GetDefaultView(grid.ItemsSource);
        if (view == null) return;

        view.Filter = row =>
        {
            if (row is not ResxRow r) return false;
            var cellValue = GetCellStringValue(r, colName);
            return filterType switch
            {
                FilterType.Contains => !string.IsNullOrEmpty(filterText) &&
                    (cellValue?.Contains(filterText, StringComparison.OrdinalIgnoreCase) == true),
                FilterType.NotContains => string.IsNullOrEmpty(filterText) ||
                    (cellValue?.Contains(filterText, StringComparison.OrdinalIgnoreCase) != true),
                FilterType.IsEmpty => string.IsNullOrEmpty(cellValue),
                FilterType.IsNotEmpty => !string.IsNullOrEmpty(cellValue),
                _ => true
            };
        };
        view.Refresh();
        onFilterApplied?.Invoke();
    }

    private static string? GetCellStringValue(ResxRow row, string colName)
    {
        if (colName == "Project") return row.Project;
        if (colName == "File") return row.File;
        if (colName == "Key") return row.Key;
        if (colName == "zh-CN") return row.ZhCN;
        if (colName.StartsWith("Comment."))
        {
            var lang = colName.Substring(8);
            return row.Comments.TryGetValue(lang, out var val) ? val : null;
        }
        if (colName.StartsWith("."))
        {
            var lang = colName.Substring(1);
            return row.Translations.TryGetValue(lang, out var val) ? val : null;
        }
        return null;
    }

    private static DataGridColumnHeader? GetColumnHeaderAtPoint(DataGrid grid, Point point)
    {
        var hit = VisualTreeHelper.HitTest(grid, point);
        if (hit == null) return null;

        var current = hit.VisualHit as DependencyObject;
        while (current != null)
        {
            if (current is DataGridColumnHeader header)
                return header;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    private enum FilterType
    {
        Contains,
        NotContains,
        IsEmpty,
        IsNotEmpty
    }
}
