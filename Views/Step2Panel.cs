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

public class Step2Panel : UserControl
{
    private readonly Step2ViewModel _vm;
    private readonly WrapPanel _languageTagsPanel;
    private readonly PasswordBox _apiKeyBox;
    private readonly TextBox _apiKeyTextBox;
    private readonly DockPanel _apiKeyContainer;
    private readonly ComboBox _langComboBox;
    private readonly TextBlock _allLangsAddedText;
    private readonly Border _noLangWarning;
    private readonly DataGrid _dataGrid;
    private readonly Button _startBtn;

    public Step2Panel(Step2ViewModel viewModel)
    {
        _vm = viewModel;
        DataContext = _vm;

        var rootGrid = new Grid();
        rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
        rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // === Left Panel (340px, white bg, rounded, shadow, padding 20px, scrollable) ===
        var leftBorder = new Border
        {
            Background = Brushes.White,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(20),
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 12,
                ShadowDepth = 2,
                Opacity = 0.12,
                Color = Colors.Gray
            }
        };

        var leftScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };

        var leftStack = new StackPanel();

        // Section: 源语言选择
        leftStack.Children.Add(CreateSectionHeader("源语言选择"));

        var sourceLangCard = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF4, 0xF8)),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 10, 12, 10),
            Margin = new Thickness(0, 4, 0, 20)
        };
        var sourceLangStack = new StackPanel
        {
            Orientation = Orientation.Horizontal
        };
        var lockIcon = new TextBlock
        {
            Text = "🔒",
            FontSize = 16,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        var sourceLangText = new TextBlock
        {
            Text = "中文 (zh-CN) — 源语言固定为中文",
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
            VerticalAlignment = VerticalAlignment.Center
        };
        sourceLangStack.Children.Add(lockIcon);
        sourceLangStack.Children.Add(sourceLangText);
        sourceLangCard.Child = sourceLangStack;
        leftStack.Children.Add(sourceLangCard);

        // Section: 目标语言及列配置
        leftStack.Children.Add(CreateSectionHeader("目标语言及列配置"));

        var hintLang = new TextBlock
        {
            Text = "可选语言来源于 Step 1 中添加的 .xx-XX 列",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88)),
            Margin = new Thickness(0, 0, 0, 8),
            TextWrapping = TextWrapping.Wrap
        };
        leftStack.Children.Add(hintLang);

        // Dropdown + Add button row
        var addLangRow = new DockPanel
        {
            Margin = new Thickness(0, 0, 0, 8)
        };

        var addLangBtn = new Button
        {
            Content = "添加语言",
            Padding = new Thickness(12, 5, 12, 5),
            Background = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center
        };
        addLangBtn.SetBinding(Button.CommandProperty, new Binding("AddTargetLanguageCommand"));
        DockPanel.SetDock(addLangBtn, Dock.Right);
        addLangRow.Children.Add(addLangBtn);

        _langComboBox = new ComboBox
        {
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
            DisplayMemberPath = "Name"
        };
        addLangRow.Children.Add(_langComboBox);

        leftStack.Children.Add(addLangRow);

        // Warning when no available langs
        _noLangWarning = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xF8, 0xE1)),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(10, 6, 10, 6),
            Margin = new Thickness(0, 0, 0, 8),
            Visibility = Visibility.Collapsed
        };
        var warningText = new TextBlock
        {
            Text = "⚠️ 没有可添加的目标语言，请先在 Step 1 中添加语言列",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0xB8, 0x86, 0x0B)),
            TextWrapping = TextWrapping.Wrap
        };
        _noLangWarning.Child = warningText;
        leftStack.Children.Add(_noLangWarning);

        // Tags panel (pill-shaped tags)
        _languageTagsPanel = new WrapPanel
        {
            Margin = new Thickness(0, 0, 0, 8)
        };
        leftStack.Children.Add(_languageTagsPanel);

        // All langs added text
        _allLangsAddedText = new TextBlock
        {
            Text = "✅ 已添加所有可用目标列",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x10)),
            Margin = new Thickness(0, 0, 0, 8),
            Visibility = Visibility.Collapsed
        };
        leftStack.Children.Add(_allLangsAddedText);

        // Section: 翻译模型配置
        leftStack.Children.Add(CreateSectionHeader("翻译模型配置"));

        // Model ComboBox with descriptions
        var modelLabel = new TextBlock
        {
            Text = "模型",
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
            Margin = new Thickness(0, 0, 0, 4)
        };
        leftStack.Children.Add(modelLabel);

        var modelCombo = new ComboBox
        {
            Margin = new Thickness(0, 0, 0, 12),
            DisplayMemberPath = "Display"
        };
        var modelItems = new List<ModelDisplayItem>
        {
            new("DeepSeek-V4-flash", "DeepSeek-V4-flash [快速, 低成本]"),
            new("DeepSeek-V4-pro", "DeepSeek-V4-pro [高质量, 高成本]"),
            new("mimo-v2.5-pro", "mimo-v2.5-pro [高质量, 高成本]"),
            new("mimo-v2.5", "mimo-v2.5 [快速, 低成本]")
        };
        modelCombo.ItemsSource = modelItems;
        modelCombo.SelectedIndex = 0;
        modelCombo.SetBinding(ComboBox.SelectedItemProperty, new Binding("SelectedModel")
        {
            Converter = new ModelDisplayConverter()
        });
        leftStack.Children.Add(modelCombo);

        // API Key
        var apiKeyLabel = new TextBlock
        {
            Text = "API Key",
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
            Margin = new Thickness(0, 0, 0, 4)
        };
        leftStack.Children.Add(apiKeyLabel);

        _apiKeyContainer = new DockPanel
        {
            Margin = new Thickness(0, 0, 0, 12)
        };

        var eyeBtn = new Button
        {
            Content = "👁",
            FontSize = 14,
            Padding = new Thickness(6, 2, 6, 2),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        eyeBtn.Click += OnEyeToggle;
        DockPanel.SetDock(eyeBtn, Dock.Right);
        _apiKeyContainer.Children.Add(eyeBtn);

        _apiKeyBox = new PasswordBox
        {
            Padding = new Thickness(6, 5, 6, 5),
            VerticalAlignment = VerticalAlignment.Center
        };
        _apiKeyBox.PasswordChanged += OnApiKeyChanged;

        _apiKeyTextBox = new TextBox
        {
            Padding = new Thickness(6, 5, 6, 5),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed
        };
        _apiKeyTextBox.SetBinding(TextBox.TextProperty, new Binding("ApiKey")
        {
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            Mode = BindingMode.TwoWay
        });

        _apiKeyContainer.Children.Add(_apiKeyBox);
        _apiKeyContainer.Children.Add(_apiKeyTextBox);
        leftStack.Children.Add(_apiKeyContainer);

        // Endpoint
        var endpointLabel = new TextBlock
        {
            Text = "Endpoint",
            FontSize = 13,
            Foreground = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
            Margin = new Thickness(0, 0, 0, 4)
        };
        leftStack.Children.Add(endpointLabel);

        var endpointBox = new TextBox
        {
            Padding = new Thickness(6, 5, 6, 5),
            Margin = new Thickness(0, 0, 0, 12)
        };
        endpointBox.SetBinding(TextBox.TextProperty, new Binding("Endpoint")
        {
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
        });
        leftStack.Children.Add(endpointBox);

        // Test connection button + status
        var testConnRow = new DockPanel
        {
            Margin = new Thickness(0, 0, 0, 8)
        };

        var connStatus = new TextBlock
        {
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        connStatus.SetBinding(TextBlock.TextProperty, new Binding("ConnectionStatus"));
        DockPanel.SetDock(connStatus, Dock.Right);
        testConnRow.Children.Add(connStatus);

        var testConnBtn = new Button
        {
            Content = "测试连接",
            Padding = new Thickness(12, 5, 12, 5),
            Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF4, 0xF8)),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)),
            FontWeight = FontWeights.Medium
        };
        testConnBtn.SetBinding(Button.CommandProperty, new Binding("TestConnectionCommand"));
        testConnRow.Children.Add(testConnBtn);

        leftStack.Children.Add(testConnRow);

        // Section: 翻译范围
        leftStack.Children.Add(CreateSectionHeader("翻译范围"));

        var radioAll = new RadioButton
        {
            Content = "翻译全部行",
            Margin = new Thickness(0, 4, 0, 4),
            IsChecked = true,
            FontSize = 13
        };
        radioAll.SetBinding(RadioButton.IsCheckedProperty, new Binding("TranslateAll")
        {
            Converter = new BoolToBoolConverter(false)
        });
        leftStack.Children.Add(radioAll);

        var radioSelected = new RadioButton
        {
            Content = "翻译选中行",
            Margin = new Thickness(0, 4, 0, 8),
            FontSize = 13
        };
        radioSelected.SetBinding(RadioButton.IsCheckedProperty, new Binding("TranslateAll")
        {
            Converter = new BoolToBoolConverter(true)
        });
        leftStack.Children.Add(radioSelected);

        // Big Start Translation Button
        _startBtn = new Button
        {
            Content = "🚀 开始翻译",
            Padding = new Thickness(0, 14, 0, 14),
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Background = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 16, 0, 0)
        };
        _startBtn.SetBinding(Button.CommandProperty, new Binding("StartTranslationCommand"));
        leftStack.Children.Add(_startBtn);

        // Cancel button (visible only when translating)
        var cancelBtn = new Button
        {
            Content = "⏹ 取消翻译",
            Padding = new Thickness(0, 10, 0, 10),
            FontSize = 14,
            FontWeight = FontWeights.Medium,
            Background = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            Foreground = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
            BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 8, 0, 0)
        };
        cancelBtn.SetBinding(Button.CommandProperty, new Binding("CancelTranslationCommand"));
        cancelBtn.SetBinding(VisibilityProperty, new Binding("IsTranslating")
        {
            Converter = new BoolToVisibilityConverter()
        });
        leftStack.Children.Add(cancelBtn);

        leftScroll.Content = leftStack;
        leftBorder.Child = leftScroll;
        Grid.SetColumn(leftBorder, 0);
        rootGrid.Children.Add(leftBorder);

        // === Right Panel (flex:1, scrollable) ===
        var rightPanel = new DockPanel();

        // Toolbar: "📋 数据预览" label + count
        var rightToolbar = new Border
        {
            Background = Brushes.White,
            Padding = new Thickness(16, 12, 16, 12),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        var toolbarPanel = new DockPanel();

        var countText = new TextBlock
        {
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0x88)),
            VerticalAlignment = VerticalAlignment.Center
        };
        countText.SetBinding(TextBlock.TextProperty, new Binding("Rows.Count")
        {
            StringFormat = "共 {0} 条"
        });
        DockPanel.SetDock(countText, Dock.Right);
        toolbarPanel.Children.Add(countText);

        var previewLabel = new TextBlock
        {
            Text = "📋 数据预览",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33)),
            VerticalAlignment = VerticalAlignment.Center
        };
        toolbarPanel.Children.Add(previewLabel);

        rightToolbar.Child = toolbarPanel;
        DockPanel.SetDock(rightToolbar, Dock.Top);
        rightPanel.Children.Add(rightToolbar);

        // DataGrid (read-only preview)
        _dataGrid = new DataGrid
        {
            AutoGenerateColumns = false,
            CanUserAddRows = false,
            CanUserDeleteRows = false,
            IsReadOnly = true,
            SelectionMode = DataGridSelectionMode.Extended,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            BorderThickness = new Thickness(1),
            Background = Brushes.White,
            AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(0xFA, 0xFA, 0xFA))
        };
        _dataGrid.SetBinding(DataGrid.ItemsSourceProperty, new Binding("Rows"));
        rightPanel.Children.Add(_dataGrid);

        Grid.SetColumn(rightPanel, 2);
        rootGrid.Children.Add(rightPanel);

        Content = rootGrid;

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_vm.ApiKey))
        {
            _apiKeyBox.Password = _vm.ApiKey;
        }
        RefreshLanguageTags();
        RefreshLangComboBox();
        BuildDataGridColumns();
    }

    private void OnApiKeyChanged(object sender, RoutedEventArgs e)
    {
        _vm.ApiKey = _apiKeyBox.Password;
    }

    private void OnEyeToggle(object sender, RoutedEventArgs e)
    {
        _vm.IsPasswordVisible = !_vm.IsPasswordVisible;
        if (_vm.IsPasswordVisible)
        {
            _apiKeyTextBox.Text = _apiKeyBox.Password;
            _apiKeyBox.Visibility = Visibility.Collapsed;
            _apiKeyTextBox.Visibility = Visibility.Visible;
            // Remove password box from container children, add textbox
            if (_apiKeyContainer.Children.Contains(_apiKeyBox))
                _apiKeyContainer.Children.Remove(_apiKeyBox);
            if (!_apiKeyContainer.Children.Contains(_apiKeyTextBox))
            {
                _apiKeyContainer.Children.Insert(0, _apiKeyTextBox);
            }
        }
        else
        {
            _apiKeyBox.Password = _apiKeyTextBox.Text;
            _apiKeyTextBox.Visibility = Visibility.Collapsed;
            _apiKeyBox.Visibility = Visibility.Visible;
            if (_apiKeyContainer.Children.Contains(_apiKeyTextBox))
                _apiKeyContainer.Children.Remove(_apiKeyTextBox);
            if (!_apiKeyContainer.Children.Contains(_apiKeyBox))
            {
                _apiKeyContainer.Children.Insert(0, _apiKeyBox);
            }
        }
    }

    private void RefreshLangComboBox()
    {
        var availableLangs = LanguageDefinitions.All
            .Where(l => _vm.LanguageColumns.Any(c => c == $".{l.Code}"))
            .Where(l => !_vm.TargetLanguages.Contains(l.Code))
            .ToList();

        _langComboBox.ItemsSource = availableLangs;
        _langComboBox.DisplayMemberPath = "Name";

        if (availableLangs.Count == 0)
        {
            _noLangWarning.Visibility = _vm.LanguageColumns.Count == 0
                ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            _noLangWarning.Visibility = Visibility.Collapsed;
            _langComboBox.SelectedIndex = 0;
        }

        // Check if all langs added
        var allTargetable = LanguageDefinitions.All
            .Where(l => _vm.LanguageColumns.Any(c => c == $".{l.Code}"))
            .Select(l => l.Code)
            .ToList();
        _allLangsAddedText.Visibility = allTargetable.Count > 0 && allTargetable.All(c => _vm.TargetLanguages.Contains(c))
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshLanguageTags()
    {
        _languageTagsPanel.Children.Clear();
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
            var tagPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };

            var langText = new TextBlock
            {
                Text = $"{displayName} ({lang})",
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)),
                Margin = new Thickness(0, 0, 4, 0)
            };
            tagPanel.Children.Add(langText);

            var removeBtn = new Button
            {
                Content = "×",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(4, 0, 4, 0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Tag = lang,
                Cursor = System.Windows.Input.Cursors.Hand,
                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)),
                VerticalAlignment = VerticalAlignment.Center
            };
            removeBtn.Click += OnRemoveLanguage;
            tagPanel.Children.Add(removeBtn);

            tagBorder.Child = tagPanel;
            _languageTagsPanel.Children.Add(tagBorder);
        }

        RefreshLangComboBox();
    }

    private void OnRemoveLanguage(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string lang)
        {
            _vm.RemoveTargetLanguageCommand.Execute(lang);
            RefreshLanguageTags();
        }
    }

    private void BuildDataGridColumns()
    {
        _dataGrid.Columns.Clear();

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
            IsReadOnly = true,
            Width = new DataGridLength(1, DataGridLengthUnitType.Star)
        };
        zhCNCol.Binding = new Binding("ZhCN");
        _dataGrid.Columns.Add(zhCNCol);

        foreach (var colName in _vm.ColumnNames)
        {
            if (colName == "Project" || colName == "File" || colName == "Key" || colName == "zh-CN")
                continue;

            var isComment = colName.StartsWith("Comment.");
            var langCode = isComment ? colName.Substring(8) : colName.StartsWith(".") ? colName.Substring(1) : colName;

            var col = new DataGridTextColumn
            {
                Header = colName,
                IsReadOnly = true,
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            };

            if (isComment)
            {
                col.Binding = new Binding($"Comments[{langCode}]");
            }
            else if (colName.StartsWith("."))
            {
                col.Binding = new Binding($"Translations[{langCode}]");
            }
            else
            {
                col.Binding = new Binding(colName);
            }

            _dataGrid.Columns.Add(col);
        }
    }

    private static Border CreateSectionHeader(string text)
    {
        var border = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 0, 0, 6),
            Margin = new Thickness(0, 0, 0, 10)
        };
        var textBlock = new TextBlock
        {
            Text = text,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33))
        };
        border.Child = textBlock;
        return border;
    }
}

/// <summary>
/// Display item for model ComboBox with description
/// </summary>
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

/// <summary>
/// Converts between ModelDisplayItem and string model name
/// </summary>
public class ModelDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        return value;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is ModelDisplayItem item)
            return item.Value;
        return value;
    }
}

/// <summary>
/// Converts bool to Visibility
/// </summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is bool b)
            return b ? Visibility.Visible : Visibility.Collapsed;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is Visibility v)
            return v == Visibility.Visible;
        return false;
    }
}

/// <summary>
/// Converts bool to bool with inversion support for RadioButton bindings.
/// When isInverse=true, inverts the bool value.
/// </summary>
public class BoolToBoolConverter : IValueConverter
{
    private readonly bool _inverse;

    public BoolToBoolConverter(bool inverse = false)
    {
        _inverse = inverse;
    }

    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is bool b)
            return _inverse ? !b : b;
        return false;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is bool b)
            return _inverse ? !b : b;
        return false;
    }
}
