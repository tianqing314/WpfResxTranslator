using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using WpfResxTranslator.Helpers;
using WpfResxTranslator.Models;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

public partial class Step1Panel : UserControl
{
    private readonly Step1ViewModel _vm;
    private readonly DispatcherTimer _searchDebounceTimer;
    private readonly DispatcherTimer _refreshTimer;

    public Step1Panel(Step1ViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _searchDebounceTimer.Tick += OnSearchDebounceTick;

        // 延迟刷新定时器：等 DataGrid 完全渲染后再刷新行样式
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _refreshTimer.Tick += OnRefreshTick;

        _vm.Rows.CollectionChanged += (_, _) =>
        {
            UpdateViewState();
            // 数据变化后延迟刷新所有可见行
            _refreshTimer.Stop();
            _refreshTimer.Start();
        };
        _vm.ColumnsChanged += () =>
        {
            BuildColumns();
            MainGrid.Items.Refresh();
            _refreshTimer.Stop();
            _refreshTimer.Start();
        };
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
        SearchWatermark.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Visible : Visibility.Collapsed;
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private void OnSearchDebounceTick(object? sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        _vm.SearchText = SearchBox.Text;
        UpdateRowCount();
        // 搜索过滤后刷新行样式
        _refreshTimer.Stop();
        _refreshTimer.Start();
    }

    // ─── 延迟刷新：等待 DataGrid 完成渲染后刷新所有可见行 ───

    private void OnRefreshTick(object? sender, EventArgs e)
    {
        _refreshTimer.Stop();
        RefreshAllVisibleRows();
    }

    private void RefreshAllVisibleRows()
    {
        foreach (var item in MainGrid.ItemContainerGenerator.Items)
        {
            var container = MainGrid.ItemContainerGenerator.ContainerFromItem(item) as DataGridRow;
            if (container != null && container.DataContext is ResxRow resxRow)
            {
                var displayIndex = GetDisplayIndex(resxRow);
                DataGridHelper.RefreshRowCells(container, MainGrid, resxRow,
                    container.IsSelected, container.IsMouseOver, displayIndex);
            }
        }
    }

    /// <summary>获取行在 CollectionView 中的实际显示序号（1-based）</summary>
    private int GetDisplayIndex(ResxRow row)
    {
        var view = CollectionViewSource.GetDefaultView(_vm.Rows);
        if (view != null)
        {
            int idx = 0;
            foreach (var item in view)
            {
                idx++;
                if (ReferenceEquals(item, row))
                    return idx;
            }
        }
        return _vm.Rows.IndexOf(row) + 1;
    }

    // ─── 行加载/卸载：事件驱动行样式刷新 ───

    private void OnLoadingRow(object sender, DataGridRowEventArgs e)
    {
        e.Row.Header = null;
        e.Row.Loaded += OnRowLoaded;
        e.Row.MouseEnter += OnRowMouseEnter;
        e.Row.MouseLeave += OnRowMouseLeave;
        e.Row.Selected += OnRowSelected;
        e.Row.Unselected += OnRowUnselected;
    }

    private void OnUnloadingRow(object sender, DataGridRowEventArgs e)
    {
        e.Row.Loaded -= OnRowLoaded;
        e.Row.MouseEnter -= OnRowMouseEnter;
        e.Row.MouseLeave -= OnRowMouseLeave;
        e.Row.Selected -= OnRowSelected;
        e.Row.Unselected -= OnRowUnselected;
    }

    private void OnRowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not DataGridRow row || row.DataContext is not ResxRow resxRow) return;
        row.Header = null;
        var displayIndex = GetDisplayIndex(resxRow);
        DataGridHelper.RefreshRowCells(row, MainGrid, resxRow,
            row.IsSelected, row.IsMouseOver, displayIndex);
    }

    private void OnRowMouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is not DataGridRow row || row.DataContext is not ResxRow resxRow) return;
        var displayIndex = GetDisplayIndex(resxRow);
        DataGridHelper.RefreshRowCells(row, MainGrid, resxRow,
            row.IsSelected, true, displayIndex);
    }

    private void OnRowMouseLeave(object sender, MouseEventArgs e)
    {
        if (sender is not DataGridRow row || row.DataContext is not ResxRow resxRow) return;
        var displayIndex = GetDisplayIndex(resxRow);
        DataGridHelper.RefreshRowCells(row, MainGrid, resxRow,
            row.IsSelected, false, displayIndex);
    }

    private void OnRowSelected(object sender, RoutedEventArgs e)
    {
        if (sender is not DataGridRow row || row.DataContext is not ResxRow resxRow) return;
        var displayIndex = GetDisplayIndex(resxRow);
        DataGridHelper.RefreshRowCells(row, MainGrid, resxRow,
            true, row.IsMouseOver, displayIndex);
    }

    private void OnRowUnselected(object sender, RoutedEventArgs e)
    {
        if (sender is not DataGridRow row || row.DataContext is not ResxRow resxRow) return;
        var displayIndex = GetDisplayIndex(resxRow);
        DataGridHelper.RefreshRowCells(row, MainGrid, resxRow,
            false, row.IsMouseOver, displayIndex);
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
        _refreshTimer.Stop();
        _refreshTimer.Start();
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
        DataGridHelper.BuildColumns(MainGrid, _vm.ColumnNames, new ColumnBuildOptions
        {
            ShowRowIndex = true,
            UpdateSourceTrigger = true,
            TextWrap = true,
            FixedColumnsReadOnly = false
        },
        onApplyFirstRow: colName =>
        {
            _vm.ApplyFirstRowToColumn(colName);
            MainGrid.Items.Refresh();
        });

        ColumnHeaderContextMenuHelper.Attach(
            MainGrid,
            _vm.Rows,
            applyFirstRow: (colName, firstVal) =>
            {
                _vm.ApplyFirstRowToColumn(colName);
                MainGrid.Items.Refresh();
                UpdateRowCount();
            },
            onFilterApplied: () => UpdateRowCount()
        );
    }
}
