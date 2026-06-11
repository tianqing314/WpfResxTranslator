using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WpfResxTranslator.Converters;
using WpfResxTranslator.Models;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

public partial class Step1Panel : UserControl
{
    private readonly Step1ViewModel _vm;
    private readonly DispatcherTimer _searchDebounceTimer;

    private static readonly SolidColorBrush PrimaryBrush      = new(Color.FromRgb(0,   120, 212));
    private static readonly SolidColorBrush GrayBgBrush       = new(Color.FromRgb(240, 240, 240));
    private static readonly SolidColorBrush LightBlueBgBrush  = new(Color.FromRgb(232, 244, 253));
    private static readonly SolidColorBrush LightYellowBgBrush = new(Color.FromRgb(255, 253, 231));
    private static readonly SolidColorBrush FailedBgBrush     = new(Color.FromRgb(255, 240, 240));

    public Step1Panel(Step1ViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _searchDebounceTimer.Tick += OnSearchDebounceTick;

        _vm.Rows.CollectionChanged += (_, _) => UpdateViewState();
        Loaded += OnLoaded;
        UpdateViewState();
    }

    // ─── 卡片点击 ───

    private void OnScanCardClick(object sender, MouseButtonEventArgs e)
        => InvokeCommand(_vm.ScanProjectCommand);

    private void OnImportCardClick(object sender, MouseButtonEventArgs e)
        => InvokeCommand(_vm.ImportExcelCommand);

    private static void InvokeCommand(ICommand cmd)
    {
        if (cmd?.CanExecute(null) == true)
            cmd.Execute(null);
    }

    // ─── 搜索（防抖 300ms）───

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private void OnSearchDebounceTick(object? sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        _vm.SearchText = SearchBox.Text;
        UpdateRowCount();
    }

    // ─── 行加载/卸载：用于设置 Cell 背景 ───

    private void OnLoadingRow(object sender, DataGridRowEventArgs e)
    {
        e.Row.Header = null;
        e.Row.Loaded += OnRowLoaded;
    }

    private void OnUnloadingRow(object sender, DataGridRowEventArgs e)
    {
        e.Row.Loaded -= OnRowLoaded;
    }

    private void OnRowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not DataGridRow row || row.DataContext is not ResxRow resxRow) return;
        row.Header = null;

        for (int i = 0; i < MainGrid.Columns.Count; i++)
        {
            var column = MainGrid.Columns[i];
            var cell = GetCell(row, i);
            if (cell == null) continue;

            ApplyCellBackground(cell, column, resxRow, row.IsSelected, row.GetIndex() + 1);
        }
    }

    private DataGridCell? GetCell(DataGridRow row, int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= MainGrid.Columns.Count) return null;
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

    private void ApplyCellBackground(DataGridCell cell, DataGridColumn column, ResxRow row, bool isSelected, int rowIndex)
    {
        if (column.Header is not string header) return;

        if (header == "#")
        {
            cell.Background = isSelected ? PrimaryBrush : GrayBgBrush;
            if (cell.Content is TextBlock tb)
            {
                tb.Text = rowIndex.ToString();
                tb.HorizontalAlignment = HorizontalAlignment.Center;
                tb.FontSize = 12;
                tb.Foreground = isSelected ? Brushes.White : new SolidColorBrush(Color.FromRgb(153, 153, 153));
            }
        }
        else if (header == "Project" || header == "File")
        {
            cell.Background = GrayBgBrush;
        }
        else if (header == "Key")
        {
            cell.Background = LightBlueBgBrush;
        }
        else if (header.StartsWith("Comment."))
        {
            cell.Background = LightYellowBgBrush;
        }
        else if (header.StartsWith("."))
        {
            var langCode = header.Substring(1);
            if (row.Failed.Contains(langCode))
            {
                cell.Background = FailedBgBrush;
                cell.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 53, 69));
                cell.BorderThickness = new Thickness(1);
            }
            else if (row.Translated.Contains(langCode))
            {
                cell.Background = new SolidColorBrush(Color.FromArgb(20, 0, 120, 212));
            }
        }
    }

    // ─── 视图状态切换 ───

    private void UpdateViewState()
    {
        var hasRows = _vm.Rows.Count > 0;
        EmptyStatePanel.Visibility = hasRows ? Visibility.Collapsed : Visibility.Visible;
        DataStatePanel.Visibility = hasRows ? Visibility.Visible : Visibility.Collapsed;

        if (hasRows)
        {
            if (MainGrid.Columns.Count == 0)
                BuildColumns();
            UpdateRowCount();
            UpdateProjectCombo();
        }
    }

    private void UpdateProjectCombo()
    {
        var projects = _vm.Rows.Select(r => r.Project)
                                 .Where(p => !string.IsNullOrWhiteSpace(p))
                                 .Distinct()
                                 .ToList();
        var current = ProjectCombo.SelectedItem as string;
        ProjectCombo.ItemsSource = projects;
        if (projects.Count > 0)
        {
            ProjectCombo.SelectedItem = (current != null && projects.Contains(current)) ? current : projects[0];
        }
    }

    private void OnProjectComboChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProjectCombo.SelectedItem is not string project) return;
        var view = CollectionViewSource.GetDefaultView(_vm.Rows);
        if (view == null) return;
        // 合并项目过滤 + 搜索过滤
        view.Filter = row =>
        {
            if (row is not ResxRow r) return false;
            if (!string.Equals(r.Project, project, StringComparison.Ordinal)) return false;
            var s = _vm.SearchText;
            if (string.IsNullOrWhiteSpace(s)) return true;
            s = s.ToLower();
            return r.Key.ToLower().Contains(s)
                || r.ZhCN.ToLower().Contains(s)
                || r.File.ToLower().Contains(s)
                || r.Translations.Values.Any(v => v?.ToLower().Contains(s) == true)
                || r.Comments.Values.Any(v => v?.ToLower().Contains(s) == true);
        };
        view.Refresh();
        UpdateRowCount();
    }

    private void UpdateRowCount()
    {
        var view = CollectionViewSource.GetDefaultView(_vm.Rows);
        var count = view?.Cast<object>().Count() ?? _vm.Rows.Count;
        RowCountText.Text = $"共 {count} 条";
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_vm.Rows.Count > 0 && MainGrid.Columns.Count == 0)
            BuildColumns();
    }

    // ─── 动态构建 DataGrid 列 ───

    private void BuildColumns()
    {
        MainGrid.Columns.Clear();

        // # 行号列
        MainGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "#",
            IsReadOnly = true,
            Width = new DataGridLength(40),
            Binding = new Binding
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(DataGridRow), 1),
                Converter = new RowToIndexConverter()
            }
        });

        // Project
        MainGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "Project",
            IsReadOnly = true,
            Width = new DataGridLength(100),
            Binding = new Binding("Project")
        });

        // File
        MainGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "File",
            IsReadOnly = true,
            Width = new DataGridLength(120),
            Binding = new Binding("File")
        });

        // Key（等宽字体）
        var keyCol = new DataGridTextColumn
        {
            Header = "Key",
            IsReadOnly = true,
            Width = new DataGridLength(150),
            Binding = new Binding("Key")
        };
        keyCol.ElementStyle = MakeMonospaceStyle();
        MainGrid.Columns.Add(keyCol);

        // zh-CN
        var zhCol = new DataGridTextColumn
        {
            Header = "zh-CN",
            IsReadOnly = true,
            Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            Binding = new Binding("ZhCN")
        };
        zhCol.ElementStyle = MakeMonospaceStyle(wrap: true);
        MainGrid.Columns.Add(zhCol);

        // 动态列
        foreach (var colName in _vm.ColumnNames)
        {
            if (colName is "Project" or "File" or "Key" or "zh-CN") continue;

            var isComment = colName.StartsWith("Comment.");
            var isTranslation = colName.StartsWith(".");
            var langCode = isComment ? colName.Substring(8) : isTranslation ? colName.Substring(1) : colName;

            var col = new DataGridTextColumn
            {
                Header = colName,
                IsReadOnly = false,
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            };

            var elementStyle = new Style(typeof(TextBlock));
            elementStyle.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));

            if (isComment)
            {
                col.Binding = new Binding($"Comments[{langCode}]")
                { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };
            }
            else if (isTranslation)
            {
                col.Binding = new Binding($"Translations[{langCode}]")
                { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };
                elementStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas")));
            }
            else
            {
                col.Binding = new Binding(colName) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };
            }

            col.ElementStyle = elementStyle;
            MainGrid.Columns.Add(col);
        }
    }

    private static Style MakeMonospaceStyle(bool wrap = false)
    {
        var style = new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas")));
        if (wrap) style.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
        return style;
    }
}
