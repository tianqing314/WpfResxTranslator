using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WpfResxTranslator.Helpers;
using WpfResxTranslator.Models;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

/// <summary>
/// Step2Panel — 翻译配置 + 数据预览
/// </summary>
public partial class Step2Panel : UserControl
{
    private readonly Step2ViewModel _vm;
    private readonly DispatcherTimer _searchDebounceTimer;

    public Step2Panel(Step2ViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;

        // 搜索防抖
        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _searchDebounceTimer.Tick += OnSearchDebounceTick;

        // 模型下拉
        ModelCombo.ItemsSource = new List<ModelDisplayItem>
        {
            new("DeepSeek-V4-flash", "DeepSeek-V4-flash [快速, 低成本]"),
            new("DeepSeek-V4-pro",  "DeepSeek-V4-pro [高质量, 高成本]"),
            new("mimo-v2.5-pro",    "mimo-v2.5-pro [高质量, 高成本]"),
            new("mimo-v2.5",        "mimo-v2.5 [快速, 低成本]")
        };
        ModelCombo.SelectedIndex = 0;
        ModelCombo.SetBinding(ComboBox.SelectedItemProperty, new Binding(nameof(Step2ViewModel.SelectedModel))
        {
            Converter = (IValueConverter)Resources["ModelDisplay"]
        });

        Loaded += OnLoaded;
        IsVisibleChanged += OnIsVisibleChanged;
        _vm.PropertyChanged += OnVmPropertyChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_vm.ApiKey))
            ApiKeyBox.Password = _vm.ApiKey;
        RefreshAll();
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        // 每次面板被切换进来时重新加载 Step1 传过来的数据
        if (IsVisible)
            RefreshAll();
    }

    private void RefreshAll()
    {
        RefreshLanguageTags();
        RefreshLangComboBox();
        BuildDataGridColumns();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Step2ViewModel.ApiKey))
        {
            if (ApiKeyBox.Password != _vm.ApiKey)
                ApiKeyBox.Password = _vm.ApiKey ?? string.Empty;
        }
    }

    private void OnApiKeyChanged(object sender, RoutedEventArgs e)
    {
        _vm.ApiKey = ApiKeyBox.Password;
    }

    private void OnEyeToggle(object sender, RoutedEventArgs e)
    {
        _vm.IsPasswordVisible = !_vm.IsPasswordVisible;
        if (_vm.IsPasswordVisible)
        {
            ApiKeyTextBox.Text = ApiKeyBox.Password;
            ApiKeyBox.Visibility = Visibility.Collapsed;
            ApiKeyTextBox.Visibility = Visibility.Visible;
            EyeIcon.Text = "\uE890"; // Hide
        }
        else
        {
            ApiKeyBox.Password = ApiKeyTextBox.Text ?? string.Empty;
            ApiKeyTextBox.Visibility = Visibility.Collapsed;
            ApiKeyBox.Visibility = Visibility.Visible;
            EyeIcon.Text = "\uE7B3"; // View
        }
    }

    private void RefreshLangComboBox()
    {
        var availableLangs = LanguageDefinitions.All
            .Where(l => _vm.LanguageColumns.Any(c => c == $".{l.Code}"))
            .Where(l => !_vm.TargetLanguages.Contains(l.Code))
            .ToList();

        LangComboBox.ItemsSource = availableLangs;
        LangComboBox.DisplayMemberPath = "Name";

        if (availableLangs.Count == 0)
        {
            NoLangWarning.Visibility = _vm.LanguageColumns.Count == 0
                ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            NoLangWarning.Visibility = Visibility.Collapsed;
            LangComboBox.SelectedIndex = 0;
        }

        var allTargetable = LanguageDefinitions.All
            .Where(l => _vm.LanguageColumns.Any(c => c == $".{l.Code}"))
            .Select(l => l.Code)
            .ToList();
        AllLangsAddedText.Visibility = allTargetable.Count > 0 && allTargetable.All(c => _vm.TargetLanguages.Contains(c))
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshLanguageTags()
    {
        LanguageTagsPanel.Children.Clear();
        foreach (var lang in _vm.TargetLanguages.ToList())
        {
            var langDef = LanguageDefinitions.All.FirstOrDefault(l => l.Code == lang);
            var displayName = langDef?.Name ?? lang;

            var tagBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xF4, 0xFD)),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(12, 5, 6, 5),
                Margin = new Thickness(0, 0, 6, 6)
            };
            var tagPanel = new StackPanel { Orientation = Orientation.Horizontal };

            tagPanel.Children.Add(new TextBlock
            {
                Text = $"{displayName} ({lang})",
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)),
                Margin = new Thickness(0, 0, 4, 0)
            });

            var removeBtn = new Button
            {
                Content = "×",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(4, 0, 4, 0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Tag = lang,
                Cursor = Cursors.Hand,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)),
                VerticalAlignment = VerticalAlignment.Center
            };
            removeBtn.Click += OnRemoveLanguage;
            tagPanel.Children.Add(removeBtn);

            tagBorder.Child = tagPanel;
            LanguageTagsPanel.Children.Add(tagBorder);
        }
        RefreshLangComboBox();
    }

    private void OnDataGridSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _vm.SelectedRowIndices.Clear();
        foreach (var item in DataGrid.SelectedItems)
        {
            if (item is ResxRow row)
            {
                var idx = _vm.Rows.IndexOf(row);
                if (idx >= 0) _vm.SelectedRowIndices.Add(idx);
            }
        }
    }

    private void OnRemoveLanguage(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string lang)
        {
            if (_vm.RemoveTargetLanguageCommand.CanExecute(lang))
                _vm.RemoveTargetLanguageCommand.Execute(lang);
        }
    }

    // ─── 搜索（防抖 300ms）───

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        // 更新水印可见性
        SearchWatermark.Visibility = string.IsNullOrEmpty(SearchBox.Text)
            ? Visibility.Visible : Visibility.Collapsed;
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private void OnSearchDebounceTick(object? sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        ApplyFilter(SearchBox.Text);
    }

    private void ApplyFilter(string searchText)
    {
        var view = CollectionViewSource.GetDefaultView(_vm.Rows);
        if (view == null) return;

        if (string.IsNullOrWhiteSpace(searchText))
        {
            view.Filter = null;
        }
        else
        {
            var s = searchText.ToLower();
            view.Filter = row =>
            {
                if (row is not ResxRow r) return false;
                return r.Key.ToLower().Contains(s)
                    || r.ZhCN.ToLower().Contains(s)
                    || r.Project.ToLower().Contains(s)
                    || r.File.ToLower().Contains(s)
                    || r.Translations.Values.Any(v => v?.ToLower().Contains(s) == true)
                    || r.Comments.Values.Any(v => v?.ToLower().Contains(s) == true);
            };
        }
        view.Refresh();
    }

    private void BuildDataGridColumns()
    {
        DataGridHelper.BuildColumns(DataGrid, _vm.ColumnNames);

        // 添加列头右键菜单（筛选 + 一键应用首行值）
        ColumnHeaderContextMenuHelper.Attach(
            DataGrid,
            _vm.Rows,
            applyFirstRow: (colName, firstVal) =>
            {
                if (colName == "Project")
                {
                    foreach (var row in _vm.Rows) row.Project = firstVal;
                }
                else if (colName == "File")
                {
                    foreach (var row in _vm.Rows) row.File = firstVal;
                }
                DataGrid.Items.Refresh();
                System.Windows.MessageBox.Show($"已将首行值 '{firstVal}' 应用到所有行的 {colName} 列", "提示");
            },
            onFilterApplied: null
        );
    }
}

/// <summary>模型 ComboBox 显示项（含描述）。</summary>
public class ModelDisplayItem
{
    public string Value { get; }
    public string Display { get; }
    public ModelDisplayItem(string value, string display)
    {
        Value = value;
        Display = display;
    }
    public override string ToString() => Display;
}
