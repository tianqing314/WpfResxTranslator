using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Data;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel;
using WpfResxTranslator.ViewModels;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Views;

public class Step1Panel : UserControl
{
    private readonly Step1ViewModel _vm;
    private readonly Border _emptyStatePanel;
    private readonly Border _dataStatePanel;
    private DataGrid _dataGrid = null!;
    private readonly TextBlock _statusTextBlock;
    private readonly ProgressBar _loadingIndicator;
    private TextBlock _rowCountText = null!;
    private TextBox _searchBox = null!;
    private readonly DispatcherTimer _searchDebounceTimer;

    private static readonly SolidColorBrush PrimaryBrush = new(Color.FromRgb(0, 120, 212));
    private static readonly SolidColorBrush DarkHeaderBrush = new(Color.FromRgb(43, 43, 43));
    private static readonly SolidColorBrush GrayBgBrush = new(Color.FromRgb(240, 240, 240));
    private static readonly SolidColorBrush LightBlueBgBrush = new(Color.FromRgb(232, 244, 253));
    private static readonly SolidColorBrush LightYellowBgBrush = new(Color.FromRgb(255, 253, 231));
    private static readonly SolidColorBrush AltRowBrush = new(Color.FromRgb(250, 250, 250));
    private static readonly SolidColorBrush HoverRowBrush = new(Color.FromRgb(237, 246, 252));
    private static readonly SolidColorBrush SelectedRowBrush = new(Color.FromRgb(208, 232, 248));
    private static readonly SolidColorBrush FailedBgBrush = new(Color.FromRgb(255, 240, 240));
    private static readonly SolidColorBrush CardBorderBrush = new(Color.FromRgb(224, 224, 224));

    public Step1Panel(Step1ViewModel viewModel)
    {
        _vm = viewModel;
        DataContext = _vm;

        // Search debounce timer
        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _searchDebounceTimer.Tick += OnSearchDebounceTick;

        var rootGrid = new Grid();
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // status bar

        // === Empty State Panel ===
        _emptyStatePanel = CreateEmptyStatePanel();
        rootGrid.Children.Add(_emptyStatePanel);
        Grid.SetRow(_emptyStatePanel, 0);

        // === Data State Panel ===
        _dataStatePanel = CreateDataStatePanel();
        _dataStatePanel.Visibility = Visibility.Collapsed;
        rootGrid.Children.Add(_dataStatePanel);
        Grid.SetRow(_dataStatePanel, 0);

        // === Status Bar ===
        var statusBarBorder = new Border
        {
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(16, 6, 16, 6),
            Background = new SolidColorBrush(Color.FromRgb(250, 250, 250))
        };
        var statusDock = new DockPanel();

        _loadingIndicator = new ProgressBar
        {
            IsIndeterminate = true,
            Height = 3,
            Visibility = Visibility.Collapsed,
            Margin = new Thickness(0, 0, 0, 4)
        };
        _loadingIndicator.SetBinding(VisibilityProperty, new Binding("IsLoading")
        {
            Converter = new BoolToVisibilityConverter()
        });
        DockPanel.SetDock(_loadingIndicator, Dock.Top);
        statusDock.Children.Add(_loadingIndicator);

        _statusTextBlock = new TextBlock
        {
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(153, 153, 153)),
            VerticalAlignment = VerticalAlignment.Center
        };
        _statusTextBlock.SetBinding(TextBlock.TextProperty, new Binding("StatusText"));
        statusDock.Children.Add(_statusTextBlock);

        statusBarBorder.Child = statusDock;
        Grid.SetRow(statusBarBorder, 1);
        rootGrid.Children.Add(statusBarBorder);

        Content = rootGrid;

        // Subscribe to collection changes
        _vm.Rows.CollectionChanged += (_, _) => UpdateViewState();
        UpdateViewState();
        Loaded += OnLoaded;
    }

    // ─── Empty State: Two Cards Side by Side ───

    private Border CreateEmptyStatePanel()
    {
        var outerPanel = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(245, 245, 245))
        };

        var centerStack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Cards container
        var cardsPanel = new WrapPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Orientation = Orientation.Horizontal
        };

        // Card 1: 扫描项目
        cardsPanel.Children.Add(CreateActionCard(
            "\U0001F4C1", "扫描项目", "自动扫描 WPF 项目中的中文文本，按 ResX 格式整理",
            "ScanProjectCommand"));

        // Spacer
        var spacer = new Border { Width = 24 };
        cardsPanel.Children.Add(spacer);

        // Card 2: 导入 Excel
        cardsPanel.Children.Add(CreateActionCard(
            "\U0001F4C4", "导入 Excel", "导入已有翻译 Excel 文件（.xlsx / .xls）",
            "ImportExcelCommand"));

        centerStack.Children.Add(cardsPanel);

        // Bottom empty hint
        var hintPanel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 32, 0, 0)
        };

        var hintIcon = new TextBlock
        {
            Text = "\U0001F4CB",
            FontSize = 40,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(189, 189, 189)),
            Margin = new Thickness(0, 0, 0, 8)
        };
        hintPanel.Children.Add(hintIcon);

        var hintText = new TextBlock
        {
            Text = "请扫描项目或导入 Excel 文件开始",
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(170, 170, 170))
        };
        hintPanel.Children.Add(hintText);

        centerStack.Children.Add(hintPanel);

        outerPanel.Child = centerStack;
        return outerPanel;
    }

    private Border CreateActionCard(string icon, string title, string description, string commandName)
    {
        var card = new Border
        {
            Width = 420,
            Background = Brushes.White,
            CornerRadius = new CornerRadius(8),
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(24),
            Margin = new Thickness(0, 0, 0, 0),
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 8,
                ShadowDepth = 2,
                Opacity = 0.1,
                Color = Colors.Black
            },
            Cursor = System.Windows.Input.Cursors.Hand
        };

        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var iconBlock = new TextBlock
        {
            Text = icon,
            FontSize = 40,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = PrimaryBrush,
            Margin = new Thickness(0, 0, 0, 12)
        };
        stack.Children.Add(iconBlock);

        var titleBlock = new TextBlock
        {
            Text = title,
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
            Margin = new Thickness(0, 0, 0, 6)
        };
        stack.Children.Add(titleBlock);

        var descBlock = new TextBlock
        {
            Text = description,
            FontSize = 13,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(153, 153, 153)),
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center
        };
        stack.Children.Add(descBlock);

        card.Child = stack;

        // Make the whole card clickable
        card.MouseLeftButtonUp += (s, e) =>
        {
            var cmd = _vm.GetType().GetProperty(commandName)?.GetValue(_vm) as System.Windows.Input.ICommand;
            if (cmd?.CanExecute(null) == true)
                cmd.Execute(null);
        };

        // Hover effects
        card.MouseEnter += (s, e) =>
        {
            card.RenderTransform = new TranslateTransform(0, -2);
            card.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 16,
                ShadowDepth = 4,
                Opacity = 0.18,
                Color = Colors.Black
            };
        };
        card.MouseLeave += (s, e) =>
        {
            card.RenderTransform = new TranslateTransform(0, 0);
            card.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 8,
                ShadowDepth = 2,
                Opacity = 0.1,
                Color = Colors.Black
            };
        };

        return card;
    }

    // ─── Data State: Toolbar + DataGrid ───

    private Border CreateDataStatePanel()
    {
        var panel = new Border
        {
            Background = Brushes.White
        };

        var panelGrid = new Grid();
        panelGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // toolbar
        panelGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // datagrid

        // ── Toolbar ──
        var toolbarBorder = new Border
        {
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(16, 12, 16, 12)
        };
        var toolbarDock = new DockPanel();

        // Left: Add Column button
        var addColBtn = CreateOutlineButton("＋ 添加列");
        addColBtn.SetBinding(Button.CommandProperty, new Binding("AddColumnCommand"));
        DockPanel.SetDock(addColBtn, Dock.Left);
        toolbarDock.Children.Add(addColBtn);

        // Left: Import Excel button
        var importBtn = CreateOutlineButton("导入已有 Excel");
        importBtn.SetBinding(Button.CommandProperty, new Binding("ImportExcelCommand"));
        DockPanel.SetDock(importBtn, Dock.Left);
        toolbarDock.Children.Add(importBtn);

        // Right: Row count text
        _rowCountText = new TextBlock
        {
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(153, 153, 153)),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0)
        };
        DockPanel.SetDock(_rowCountText, Dock.Right);
        toolbarDock.Children.Add(_rowCountText);

        // Center: Search box
        var searchBorder = new Border
        {
            Margin = new Thickness(10, 0, 10, 0),
            MaxWidth = 320,
            Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
            CornerRadius = new CornerRadius(4),
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1)
        };
        var searchDock = new DockPanel();

        var searchIcon = new TextBlock
        {
            Text = "\U0001F50D",
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 4, 0),
            Foreground = new SolidColorBrush(Color.FromRgb(170, 170, 170))
        };
        DockPanel.SetDock(searchIcon, Dock.Left);
        searchDock.Children.Add(searchIcon);

        _searchBox = new TextBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(4, 6, 8, 6),
            VerticalContentAlignment = VerticalAlignment.Center,
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51))
        };
        _searchBox.TextChanged += OnSearchBoxTextChanged;
        searchDock.Children.Add(_searchBox);

        searchBorder.Child = searchDock;
        toolbarDock.Children.Add(searchBorder);

        toolbarBorder.Child = toolbarDock;
        Grid.SetRow(toolbarBorder, 0);
        panelGrid.Children.Add(toolbarBorder);

        // ── DataGrid ──
        _dataGrid = new DataGrid
        {
            AutoGenerateColumns = false,
            CanUserAddRows = false,
            CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Extended,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            RowBackground = Brushes.White,
            AlternatingRowBackground = AltRowBrush,
            HorizontalGridLinesBrush = new SolidColorBrush(Color.FromRgb(240, 240, 240)),
            VerticalGridLinesBrush = new SolidColorBrush(Color.FromRgb(240, 240, 240)),
            RowHeaderWidth = 0,
            FontSize = 13,
            SelectionUnit = DataGridSelectionUnit.FullRow
        };
        _dataGrid.SetBinding(DataGrid.ItemsSourceProperty, new Binding("Rows"));

        // Row hover and selection styling
        _dataGrid.LoadingRow += OnLoadingRow;
        _dataGrid.UnloadingRow += OnUnloadingRow;

        // Style the column headers
        var headerStyle = new Style(typeof(DataGridColumnHeader));
        headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BackgroundProperty, DarkHeaderBrush));
        headerStyle.Setters.Add(new Setter(DataGridColumnHeader.ForegroundProperty, Brushes.White));
        headerStyle.Setters.Add(new Setter(DataGridColumnHeader.FontWeightProperty, FontWeights.SemiBold));
        headerStyle.Setters.Add(new Setter(DataGridColumnHeader.FontSizeProperty, 12.0));
        headerStyle.Setters.Add(new Setter(DataGridColumnHeader.PaddingProperty, new Thickness(8, 6, 8, 6)));
        headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(60, 60, 60))));
        headerStyle.Setters.Add(new Setter(DataGridColumnHeader.BorderThicknessProperty, new Thickness(0, 0, 1, 0)));
        _dataGrid.ColumnHeaderStyle = headerStyle;

        // Style rows
        var rowStyle = new Style(typeof(DataGridRow));
        rowStyle.Setters.Add(new Setter(DataGridRow.HeightProperty, Double.NaN));
        var rowTriggerHover = new Trigger { Property = DataGridRow.IsMouseOverProperty, Value = true };
        rowTriggerHover.Setters.Add(new Setter(DataGridRow.BackgroundProperty, HoverRowBrush));
        rowStyle.Triggers.Add(rowTriggerHover);
        var rowTriggerSelected = new Trigger { Property = DataGridRow.IsSelectedProperty, Value = true };
        rowTriggerSelected.Setters.Add(new Setter(DataGridRow.BackgroundProperty, SelectedRowBrush));
        rowStyle.Triggers.Add(rowTriggerSelected);
        _dataGrid.RowStyle = rowStyle;

        // Cell style
        var cellStyle = new Style(typeof(DataGridCell));
        cellStyle.Setters.Add(new Setter(DataGridCell.BorderBrushProperty, Brushes.Transparent));
        cellStyle.Setters.Add(new Setter(DataGridCell.PaddingProperty, new Thickness(4, 2, 4, 2)));
        cellStyle.Setters.Add(new Setter(DataGridCell.FocusVisualStyleProperty, null));
        var cellTriggerSelected = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
        cellTriggerSelected.Setters.Add(new Setter(DataGridCell.BackgroundProperty, Brushes.Transparent));
        cellTriggerSelected.Setters.Add(new Setter(DataGridCell.ForegroundProperty, new SolidColorBrush(Color.FromRgb(51, 51, 51))));
        cellTriggerSelected.Setters.Add(new Setter(DataGridCell.BorderBrushProperty, Brushes.Transparent));
        cellStyle.Triggers.Add(cellTriggerSelected);
        _dataGrid.CellStyle = cellStyle;

        Grid.SetRow(_dataGrid, 1);
        panelGrid.Children.Add(_dataGrid);

        panel.Child = panelGrid;
        return panel;
    }

    private Button CreateOutlineButton(string text)
    {
        var btn = new Button
        {
            Content = text,
            Padding = new Thickness(10, 4, 10, 4),
            Margin = new Thickness(0, 0, 8, 0),
            FontSize = 12,
            Background = Brushes.Transparent,
            Foreground = PrimaryBrush,
            BorderBrush = PrimaryBrush,
            BorderThickness = new Thickness(1),
            Cursor = System.Windows.Input.Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center
        };
        btn.MouseEnter += (s, e) =>
        {
            btn.Background = new SolidColorBrush(Color.FromArgb(20, 0, 120, 212));
        };
        btn.MouseLeave += (s, e) =>
        {
            btn.Background = Brushes.Transparent;
        };
        return btn;
    }

    // ─── Search Debounce ───

    private void OnSearchBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private void OnSearchDebounceTick(object? sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        _vm.SearchText = _searchBox.Text;
        UpdateRowCount();
    }

    // ─── Row Events ───

    private void OnLoadingRow(object? sender, DataGridRowEventArgs e)
    {
        e.Row.Header = null;
        e.Row.Loaded += OnRowLoaded;
    }

    private void OnUnloadingRow(object? sender, DataGridRowEventArgs e)
    {
        e.Row.Loaded -= OnRowLoaded;
    }

    private void OnRowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not DataGridRow row) return;
        row.Header = null;

        // Apply row number to the first cell if it's the # column
        var rowIndex = row.GetIndex() + 1;

        // Apply cell backgrounds based on column type
        if (row.DataContext is not ResxRow resxRow) return;

        for (int i = 0; i < _dataGrid.Columns.Count; i++)
        {
            var column = _dataGrid.Columns[i];
            if (i >= VisualTreeHelper.GetChildrenCount(row) - 1) break;

            // Find the cell
            var cell = GetCell(row, i);
            if (cell == null) continue;

            // Row number column - special background when selected
            if (column.Header is string headerStr && headerStr == "#")
            {
                var numBlock = cell.Content as TextBlock;
                if (numBlock != null)
                {
                    numBlock.Text = rowIndex.ToString();
                    numBlock.HorizontalAlignment = HorizontalAlignment.Center;
                    numBlock.FontSize = 12;
                }
            }

            // Apply column-specific backgrounds
            ApplyCellBackground(cell, column, resxRow, row.IsSelected);
        }
    }

    private DataGridCell? GetCell(DataGridRow row, int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= _dataGrid.Columns.Count) return null;

        var presenter = FindVisualChild<DataGridCellsPresenter>(row);
        if (presenter == null) return null;

        var cell = presenter.ItemContainerGenerator.ContainerFromIndex(columnIndex) as DataGridCell;
        return cell;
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

    private void ApplyCellBackground(DataGridCell cell, DataGridColumn column, ResxRow row, bool isSelected)
    {
        if (column.Header is not string header) return;

        if (header == "#")
        {
            cell.Background = isSelected ? PrimaryBrush : new SolidColorBrush(Color.FromRgb(245, 245, 245));
            if (cell.Content is TextBlock tb)
                tb.Foreground = isSelected ? Brushes.White : new SolidColorBrush(Color.FromRgb(153, 153, 153));
        }
        else if (header == "Project" || header == "File")
        {
            cell.Background = GrayBgBrush;
        }
        else if (header == "Key")
        {
            cell.Background = LightBlueBgBrush;
            if (cell.Content is TextBlock tb)
            {
                tb.FontFamily = new FontFamily("Consolas");
            }
        }
        else if (header == "zh-CN")
        {
            if (cell.Content is TextBlock tb)
            {
                tb.FontFamily = new FontFamily("Consolas");
            }
        }
        else if (header.StartsWith("Comment."))
        {
            cell.Background = LightYellowBgBrush;
        }
        else if (header.StartsWith("."))
        {
            var langCode = header.Substring(1);
            if (cell.Content is TextBlock tb)
            {
                tb.FontFamily = new FontFamily("Consolas");
            }

            // Failed highlight
            if (row.Failed.Contains(langCode))
            {
                cell.Background = FailedBgBrush;
                cell.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 53, 69));
                cell.BorderThickness = new Thickness(1);
            }
            // Translated indicator (blue tint)
            else if (row.Translated.Contains(langCode))
            {
                cell.Background = new SolidColorBrush(Color.FromArgb(20, 0, 120, 212));
            }
        }
    }

    // ─── View State ───

    private void UpdateViewState()
    {
        var hasRows = _vm.Rows.Count > 0;
        _emptyStatePanel.Visibility = hasRows ? Visibility.Collapsed : Visibility.Visible;
        _dataStatePanel.Visibility = hasRows ? Visibility.Visible : Visibility.Collapsed;

        if (hasRows)
        {
            if (_dataGrid.Columns.Count == 0)
                BuildColumns();
            UpdateRowCount();
        }
    }

    private void UpdateRowCount()
    {
        var view = CollectionViewSource.GetDefaultView(_vm.Rows);
        var count = view?.Cast<object>().Count() ?? _vm.Rows.Count;
        _rowCountText.Text = $"共 {count} 条";
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_vm.Rows.Count > 0 && _dataGrid.Columns.Count == 0)
            BuildColumns();
    }

    // ─── Build DataGrid Columns ───

    private void BuildColumns()
    {
        _dataGrid.Columns.Clear();

        // # column (row number)
        var numCol = new DataGridTextColumn
        {
            Header = "#",
            IsReadOnly = true,
            Width = new DataGridLength(40),
            Binding = new Binding
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(DataGridRow), 1),
                Converter = new RowToIndexConverter()
            }
        };
        _dataGrid.Columns.Add(numCol);

        // Project column
        var projectCol = new DataGridTextColumn
        {
            Header = "Project",
            IsReadOnly = true,
            Width = new DataGridLength(100)
        };
        projectCol.Binding = new Binding("Project");
        _dataGrid.Columns.Add(projectCol);

        // File column
        var fileCol = new DataGridTextColumn
        {
            Header = "File",
            IsReadOnly = true,
            Width = new DataGridLength(120)
        };
        fileCol.Binding = new Binding("File");
        _dataGrid.Columns.Add(fileCol);

        // Key column
        var keyCol = new DataGridTextColumn
        {
            Header = "Key",
            IsReadOnly = true,
            Width = new DataGridLength(150)
        };
        keyCol.Binding = new Binding("Key");
        keyCol.ElementStyle = new Style(typeof(TextBlock));
        keyCol.ElementStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas")));
        _dataGrid.Columns.Add(keyCol);

        // zh-CN column
        var zhCNCol = new DataGridTextColumn
        {
            Header = "zh-CN",
            IsReadOnly = true,
            Width = new DataGridLength(1, DataGridLengthUnitType.Star)
        };
        zhCNCol.Binding = new Binding("ZhCN");
        zhCNCol.ElementStyle = new Style(typeof(TextBlock));
        zhCNCol.ElementStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas")));
        zhCNCol.ElementStyle.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
        _dataGrid.Columns.Add(zhCNCol);

        // Dynamic columns from ColumnNames
        foreach (var colName in _vm.ColumnNames)
        {
            if (colName == "Project" || colName == "File" || colName == "Key" || colName == "zh-CN")
                continue;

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
                {
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                };
            }
            else if (isTranslation)
            {
                col.Binding = new Binding($"Translations[{langCode}]")
                {
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                };
                elementStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas")));
            }
            else
            {
                col.Binding = new Binding(colName) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };
            }

            col.ElementStyle = elementStyle;
            _dataGrid.Columns.Add(col);
        }
    }
}

// ─── Row Number Converter ───

public class RowToIndexConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is DataGridRow row)
            return row.GetIndex() + 1;
        return 0;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
