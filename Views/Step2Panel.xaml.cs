using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using WpfResxTranslator.Models;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

/// <summary>
/// Step2Panel — 翻译配置 + 数据预览
/// </summary>
public partial class Step2Panel : UserControl
{
    private readonly Step2ViewModel _vm;

    public Step2Panel(Step2ViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;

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

    private void OnRemoveLanguage(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string lang)
        {
            if (_vm.RemoveTargetLanguageCommand.CanExecute(lang))
                _vm.RemoveTargetLanguageCommand.Execute(lang);
        }
    }

    private static readonly SolidColorBrush ProjectBg = new(Color.FromRgb(0xF0, 0xF0, 0xF0));
    private static readonly SolidColorBrush KeyBg     = new(Color.FromRgb(0xE8, 0xF4, 0xFD));
    private static readonly SolidColorBrush CommentBg = new(Color.FromRgb(0xFF, 0xFD, 0xE7));
    private static readonly FontFamily MonoFont       = new("Cascadia Code, Consolas");

    private void BuildDataGridColumns()
    {
        DataGrid.Columns.Clear();

        DataGrid.Columns.Add(MakeCol("Project", new Binding("Project"), 110, ProjectBg, null));
        DataGrid.Columns.Add(MakeCol("File",    new Binding("File"),    130, ProjectBg, null));
        DataGrid.Columns.Add(MakeCol("Key",     new Binding("Key"),     160, KeyBg,     MonoFont));
        DataGrid.Columns.Add(MakeCol("zh-CN",   new Binding("ZhCN"),    200, null,      MonoFont));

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
                ? new Binding($"Comments[{langCode}]")
                : isTranslation
                    ? new Binding($"Translations[{langCode}]")
                    : new Binding(colName);

            var bg = isComment ? CommentBg : null;
            var font = isTranslation ? MonoFont : null;
            DataGrid.Columns.Add(MakeCol(colName, binding, 160, bg, font));
        }
    }

    private static DataGridTextColumn MakeCol(string header, Binding binding, double minWidth,
                                              SolidColorBrush? bg, FontFamily? font)
    {
        var col = new DataGridTextColumn
        {
            Header = header,
            IsReadOnly = true,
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
        var elemStyle = new Style(typeof(TextBlock));
        if (font != null)
            elemStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, font));
        elemStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
        col.ElementStyle = elemStyle;
        return col;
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
