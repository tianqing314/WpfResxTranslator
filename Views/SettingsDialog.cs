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

public class SettingsDialog : Window
{
    private readonly SettingsViewModel _vm;
    private readonly Dictionary<string, PasswordBox> _passwordBoxes = new();
    private readonly Dictionary<string, TextBox> _apiKeyTextBoxes = new();

    public SettingsDialog(SettingsViewModel viewModel)
    {
        _vm = viewModel;
        DataContext = _vm;

        Title = "\u2699 设置";
        Width = 480;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;

        var rootStack = new StackPanel();

        // === Header: title + close button ===
        var headerBorder = new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5F5F5")),
            Padding = new Thickness(16, 12, 16, 12),
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        var headerPanel = new DockPanel();
        var headerTitle = new TextBlock
        {
            Text = "\u2699 设置",
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333")),
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(headerTitle, Dock.Left);
        headerPanel.Children.Add(headerTitle);

        var closeHeaderBtn = new Button
        {
            Content = "\u00D7",
            FontSize = 18,
            Width = 30,
            Height = 30,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = System.Windows.Input.Cursors.Hand,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#666666"))
        };
        closeHeaderBtn.Click += (s, e) => Close();
        DockPanel.SetDock(closeHeaderBtn, Dock.Right);
        headerPanel.Children.Add(closeHeaderBtn);
        headerBorder.Child = headerPanel;
        rootStack.Children.Add(headerBorder);

        // === Body (scrollable) ===
        var bodyScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = 500
        };
        var bodyStack = new StackPanel { Margin = new Thickness(20) };

        // --- Section: 模型 API 配置 ---
        var modelSectionTitle = new TextBlock
        {
            Text = "模型 API 配置",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333")),
            Margin = new Thickness(0, 0, 0, 12)
        };
        bodyStack.Children.Add(modelSectionTitle);

        foreach (var model in _vm.Models)
        {
            var modelBorder = new Border
            {
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 12, 10, 12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            var modelRow = new Grid();
            modelRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) }); // model name
            modelRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // api key
            modelRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // endpoint
            modelRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // test button

            // Model name
            var nameBlock = new TextBlock
            {
                Text = model.ModelName,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333"))
            };
            Grid.SetColumn(nameBlock, 0);
            modelRow.Children.Add(nameBlock);

            // API Key with eye toggle
            var apiKeyPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(8, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var pwdBox = new PasswordBox
            {
                Width = 100,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (!string.IsNullOrEmpty(model.ApiKey))
                pwdBox.Password = model.ApiKey;
            pwdBox.PasswordChanged += (s, e) =>
            {
                model.ApiKey = ((PasswordBox)s!).Password;
            };
            _passwordBoxes[model.ModelName] = pwdBox;
            apiKeyPanel.Children.Add(pwdBox);

            var apiKeyTextBox = new TextBox
            {
                Width = 100,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            apiKeyTextBox.SetBinding(TextBox.TextProperty, new Binding("ApiKey") { Source = model });
            _apiKeyTextBoxes[model.ModelName] = apiKeyTextBox;
            apiKeyPanel.Children.Add(apiKeyTextBox);

            var toggleBtn = new Button
            {
                Content = "\uD83D\uDC41",
                Width = 24,
                Height = 22,
                Margin = new Thickness(2, 0, 0, 0),
                Padding = new Thickness(0),
                FontSize = 11,
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            toggleBtn.Click += (s, e) =>
            {
                model.TogglePasswordVisibilityCommand.Execute(null);
                if (model.IsPasswordVisible)
                {
                    pwdBox.Visibility = Visibility.Collapsed;
                    apiKeyTextBox.Visibility = Visibility.Visible;
                    apiKeyTextBox.Text = pwdBox.Password;
                }
                else
                {
                    pwdBox.Visibility = Visibility.Visible;
                    apiKeyTextBox.Visibility = Visibility.Collapsed;
                }
            };
            apiKeyPanel.Children.Add(toggleBtn);
            Grid.SetColumn(apiKeyPanel, 1);
            modelRow.Children.Add(apiKeyPanel);

            // Endpoint
            var endpointBox = new TextBox
            {
                Margin = new Thickness(4, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            endpointBox.SetBinding(TextBox.TextProperty, new Binding("Endpoint") { Source = model });
            Grid.SetColumn(endpointBox, 2);
            modelRow.Children.Add(endpointBox);

            // Test connection button
            var testBtn = new Button
            {
                Padding = new Thickness(8, 4, 8, 4),
                FontSize = 12,
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            testBtn.SetBinding(Button.CommandProperty, new Binding("TestConnectionCommand") { Source = model });
            testBtn.SetBinding(Button.ContentProperty, new Binding("IsConnected")
            {
                Source = model,
                Converter = new BoolToTestBtnContentConverter()
            });
            testBtn.SetBinding(Button.BackgroundProperty, new Binding("IsConnected")
            {
                Source = model,
                Converter = new BoolToTestBtnBgConverter()
            });
            testBtn.SetBinding(Button.ForegroundProperty, new Binding("IsConnected")
            {
                Source = model,
                Converter = new BoolToTestBtnFgConverter()
            });
            testBtn.SetBinding(Button.IsEnabledProperty, new Binding("IsTesting")
            {
                Source = model,
                Converter = new InvertBoolConverter()
            });
            Grid.SetColumn(testBtn, 3);
            modelRow.Children.Add(testBtn);

            modelBorder.Child = modelRow;
            bodyStack.Children.Add(modelBorder);
        }

        // --- Section: 通用设置 ---
        var generalSectionTitle = new TextBlock
        {
            Text = "通用设置",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333")),
            Margin = new Thickness(0, 16, 0, 12)
        };
        bodyStack.Children.Add(generalSectionTitle);

        // DefaultSourceLang
        var sourceLangPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 10),
            VerticalAlignment = VerticalAlignment.Center
        };
        sourceLangPanel.Children.Add(new TextBlock
        {
            Text = "默认源语言",
            FontSize = 13,
            Width = 120,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555555"))
        });
        var sourceLangCombo = new ComboBox
        {
            Width = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        sourceLangCombo.Items.Add("zh-CN");
        sourceLangCombo.Items.Add("en-US");
        sourceLangCombo.Items.Add("ja-JP");
        sourceLangCombo.Items.Add("ko-KR");
        sourceLangCombo.Items.Add("fr-FR");
        sourceLangCombo.Items.Add("de-DE");
        sourceLangCombo.Items.Add("es-ES");
        sourceLangCombo.SetBinding(ComboBox.SelectedItemProperty, new Binding("DefaultSourceLang"));
        sourceLangPanel.Children.Add(sourceLangCombo);
        bodyStack.Children.Add(sourceLangPanel);

        // DefaultTargetLangs (multi-select ListBox)
        var targetLangPanel = new StackPanel
        {
            Margin = new Thickness(0, 0, 0, 10)
        };
        var targetLangLabelPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 6)
        };
        targetLangLabelPanel.Children.Add(new TextBlock
        {
            Text = "默认目标语言",
            FontSize = 13,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555555"))
        });
        targetLangPanel.Children.Add(targetLangLabelPanel);

        var targetLangList = new ListBox
        {
            Height = 80,
            SelectionMode = SelectionMode.Multiple,
            HorizontalAlignment = HorizontalAlignment.Left,
            Width = 320
        };
        foreach (var lang in LanguageDefinitions.All)
        {
            var item = new ListBoxItem
            {
                Content = $"{lang.Name} ({lang.Code})",
                Tag = lang.Code
            };
            targetLangList.Items.Add(item);
        }
        // Pre-select from DefaultTargetLangs
        for (int i = 0; i < targetLangList.Items.Count; i++)
        {
            var listBoxItem = (ListBoxItem)targetLangList.Items[i];
            if (_vm.DefaultTargetLangs.Contains((string)listBoxItem.Tag))
                listBoxItem.IsSelected = true;
        }
        targetLangList.SelectionChanged += (s, e) =>
        {
            var selected = new List<string>();
            foreach (var item in targetLangList.SelectedItems)
            {
                if (item is ListBoxItem lbi && lbi.Tag is string code)
                    selected.Add(code);
            }
            _vm.DefaultTargetLangs = selected;
        };
        targetLangPanel.Children.Add(targetLangList);
        bodyStack.Children.Add(targetLangPanel);

        // DefaultModel
        var defaultModelPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 10),
            VerticalAlignment = VerticalAlignment.Center
        };
        defaultModelPanel.Children.Add(new TextBlock
        {
            Text = "默认模型",
            FontSize = 13,
            Width = 120,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555555"))
        });
        var modelCombo = new ComboBox
        {
            Width = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            ItemsSource = _vm.AvailableModels
        };
        modelCombo.SetBinding(ComboBox.SelectedItemProperty, new Binding("DefaultModel"));
        defaultModelPanel.Children.Add(modelCombo);
        bodyStack.Children.Add(defaultModelPanel);

        // Concurrency
        var concurrencyPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 10),
            VerticalAlignment = VerticalAlignment.Center
        };
        concurrencyPanel.Children.Add(new TextBlock
        {
            Text = "翻译并发数 (1-10)",
            FontSize = 13,
            Width = 120,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555555"))
        });
        var concurrencyBox = new TextBox
        {
            Width = 60,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };
        concurrencyBox.SetBinding(TextBox.TextProperty, new Binding("Concurrency") { StringFormat = "{}{0}" });
        concurrencyBox.PreviewTextInput += (s, e) =>
        {
            if (!char.IsDigit(e.Text, 0))
                e.Handled = true;
        };
        concurrencyBox.LostFocus += (s, e) =>
        {
            if (int.TryParse(concurrencyBox.Text, out int val))
                _vm.Concurrency = Math.Clamp(val, 1, 10);
            else
                _vm.Concurrency = 3;
        };
        concurrencyPanel.Children.Add(concurrencyBox);
        bodyStack.Children.Add(concurrencyPanel);

        bodyScroll.Content = bodyStack;
        rootStack.Children.Add(bodyScroll);

        // === Footer ===
        var footerBorder = new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F9F9F9")),
            Padding = new Thickness(16, 12, 16, 12),
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
            BorderThickness = new Thickness(0, 1, 0, 0)
        };
        var footerPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var resetBtn = new Button
        {
            Content = "重置默认",
            Padding = new Thickness(16, 6, 16, 6),
            Margin = new Thickness(0, 0, 10, 0),
            Cursor = System.Windows.Input.Cursors.Hand,
            Background = Brushes.Transparent,
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CCCCCC")),
            BorderThickness = new Thickness(1),
            FontSize = 13
        };
        resetBtn.SetBinding(Button.CommandProperty, new Binding("ResetDefaultsCommand"));
        footerPanel.Children.Add(resetBtn);

        var saveBtn = new Button
        {
            Content = "保存设置",
            Padding = new Thickness(20, 6, 20, 6),
            Cursor = System.Windows.Input.Cursors.Hand,
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4")),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontSize = 13
        };
        saveBtn.SetBinding(Button.CommandProperty, new Binding("SaveCommand"));
        footerPanel.Children.Add(saveBtn);

        footerBorder.Child = footerPanel;
        rootStack.Children.Add(footerBorder);

        Content = rootStack;
    }
}

// Value converters
public class InvertBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is bool b ? !b : value;

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is bool b ? !b : value;
}

public class BoolToTestBtnContentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is true ? "\u2705 已连接" : "测试连接";

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToTestBtnBgConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is true
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8F5E9"))
            : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F0F0"));

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToTestBtnFgConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is true
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E7D32"))
            : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333"));

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}
