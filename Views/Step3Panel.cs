using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Data;
using System.Collections.Generic;
using System.Linq;
using WpfResxTranslator.ViewModels;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Views;

public class Step3Panel : UserControl
{
    private readonly Step3ViewModel _vm;
    private readonly DataGrid _dataGrid;
    private readonly TextBlock _statsText;

    public Step3Panel(Step3ViewModel viewModel)
    {
        _vm = viewModel;
        DataContext = _vm;

        var rootPanel = new DockPanel();

        // === Table Toolbar ===
        var toolbar = new Border
        {
            Background = Brushes.White,
            Padding = new Thickness(16, 12, 16, 12),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            BorderThickness = new Thickness(0, 0, 0, 1)
        };

        var toolbarDock = new DockPanel();

        // Right-aligned stats text: "共 N 条 | 已翻译: M"
        _statsText = new TextBlock
        {
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        var statsInlines = new System.Windows.Documents.Inline[]
        {
            new System.Windows.Documents.Run("共 "),
            new System.Windows.Documents.Run { Text = "0", FontWeight = FontWeights.Medium },
            new System.Windows.Documents.Run(" 条 | 已翻译: "),
            new System.Windows.Documents.Run { Foreground = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x10)), FontWeight = FontWeights.Medium },
        };
        DockPanel.SetDock(_statsText, Dock.Right);
        toolbarDock.Children.Add(_statsText);

        // Buttons panel (left side)
        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal
        };

        // Button: 📥 导出 Excel (green/success style)
        var exportExcelBtn = new Button
        {
            Content = "📥 导出 Excel",
            Padding = new Thickness(14, 6, 14, 6),
            Background = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x10)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontWeight = FontWeights.Medium,
            FontSize = 13,
            Margin = new Thickness(0, 0, 10, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        exportExcelBtn.SetBinding(Button.CommandProperty, new Binding("ExportExcelCommand"));
        btnPanel.Children.Add(exportExcelBtn);

        // Button: 📤 导出 ResX (primary/blue style)
        var exportResxBtn = new Button
        {
            Content = "📤 导出 ResX",
            Padding = new Thickness(14, 6, 14, 6),
            Background = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontWeight = FontWeights.Medium,
            FontSize = 13,
            Margin = new Thickness(0, 0, 10, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        exportResxBtn.SetBinding(Button.CommandProperty, new Binding("ExportResxCommand"));
        btnPanel.Children.Add(exportResxBtn);

        // Button: 💾 保存会话 (ghost style)
        var saveSessionBtn = new Button
        {
            Content = "💾 保存会话",
            Padding = new Thickness(14, 6, 14, 6),
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
            FontSize = 13,
            Margin = new Thickness(0, 0, 10, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        saveSessionBtn.SetBinding(Button.CommandProperty, new Binding("SaveSessionCommand"));
        btnPanel.Children.Add(saveSessionBtn);

        // Button: 📂 加载会话 (ghost style)
        var loadSessionBtn = new Button
        {
            Content = "📂 加载会话",
            Padding = new Thickness(14, 6, 14, 6),
            Background = Brushes.Transparent,
            Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        loadSessionBtn.SetBinding(Button.CommandProperty, new Binding("LoadSessionCommand"));
        btnPanel.Children.Add(loadSessionBtn);

        toolbarDock.Children.Add(btnPanel);

        toolbar.Child = toolbarDock;
        DockPanel.SetDock(toolbar, Dock.Top);
        rootPanel.Children.Add(toolbar);

        // === DataGrid (full-featured, editable) ===
        _dataGrid = new DataGrid
        {
            AutoGenerateColumns = false,
            CanUserAddRows = false,
            CanUserDeleteRows = false,
            IsReadOnly = false,
            SelectionMode = DataGridSelectionMode.Extended,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            BorderThickness = new Thickness(1),
            Background = Brushes.White,
            AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA))
        };
        _dataGrid.SetBinding(DataGrid.ItemsSourceProperty, new Binding("Rows"));
        rootPanel.Children.Add(_dataGrid);

        Content = rootPanel;

        Loaded += OnLoaded;

        // Subscribe to VM property changes for stats
        _vm.PropertyChanged += OnVmPropertyChanged;
    }

    private void OnVmPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Step3ViewModel.TotalRows) ||
            e.PropertyName == nameof(Step3ViewModel.TranslatedCount))
        {
            UpdateStatsText();
        }
    }

    private void UpdateStatsText()
    {
        _statsText.Inlines.Clear();
        _statsText.Inlines.Add(new System.Windows.Documents.Run("共 ")
        {
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66))
        });
        _statsText.Inlines.Add(new System.Windows.Documents.Run(_vm.TotalRows.ToString())
        {
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33))
        });
        _statsText.Inlines.Add(new System.Windows.Documents.Run(" 条 | 已翻译: ")
        {
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66))
        });
        _statsText.Inlines.Add(new System.Windows.Documents.Run(_vm.TranslatedCount.ToString())
        {
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            Foreground = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x10))
        });
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        BuildDataGridColumns();
        UpdateStatsText();
    }

    private void BuildDataGridColumns()
    {
        _dataGrid.Columns.Clear();

        // Fixed columns
        var projectCol = new DataGridTextColumn
        {
            Header = "Project",
            IsReadOnly = true,
            Width = new DataGridLength(100)
        };
        projectCol.Binding = new Binding("Project");
        _dataGrid.Columns.Add(projectCol);

        var fileCol = new DataGridTextColumn
        {
            Header = "File",
            IsReadOnly = true,
            Width = new DataGridLength(120)
        };
        fileCol.Binding = new Binding("File");
        _dataGrid.Columns.Add(fileCol);

        var keyCol = new DataGridTextColumn
        {
            Header = "Key",
            IsReadOnly = true,
            Width = new DataGridLength(150)
        };
        keyCol.Binding = new Binding("Key");
        _dataGrid.Columns.Add(keyCol);

        var zhCNCol = new DataGridTextColumn
        {
            Header = "zh-CN",
            IsReadOnly = false,
            Width = new DataGridLength(1, DataGridLengthUnitType.Star)
        };
        zhCNCol.Binding = new Binding("ZhCN") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };
        _dataGrid.Columns.Add(zhCNCol);

        // Dynamic language columns from ColumnNames
        foreach (var colName in _vm.ColumnNames)
        {
            if (colName == "Project" || colName == "File" || colName == "Key" || colName == "zh-CN")
                continue;

            var isComment = colName.StartsWith("Comment.");
            var langCode = isComment ? colName.Substring(8) : colName.StartsWith(".") ? colName.Substring(1) : colName;

            var col = new DataGridTextColumn
            {
                Header = colName,
                IsReadOnly = false,
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            };

            if (isComment)
            {
                col.Binding = new Binding($"Comments[{langCode}]")
                {
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                };
            }
            else if (colName.StartsWith("."))
            {
                col.Binding = new Binding($"Translations[{langCode}]")
                {
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                };
            }
            else
            {
                col.Binding = new Binding(colName) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };
            }

            _dataGrid.Columns.Add(col);
        }
    }
}
