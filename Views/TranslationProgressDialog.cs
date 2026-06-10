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

public class TranslationProgressDialog : Window
{
    private readonly TranslationProgressViewModel _vm;
    private StackPanel _progressContent;
    private StackPanel _completedContent;

    public TranslationProgressDialog(TranslationProgressViewModel viewModel)
    {
        _vm = viewModel;
        DataContext = _vm;

        Title = "\uD83D\uDE80 正在翻译...";
        Width = 460;
        Height = 280;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;

        _vm.TranslationCompleted += OnTranslationCompleted;

        var root = new Grid();

        // === Progress content (visible during translation) ===
        _progressContent = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(32)
        };

        // Progress bar: height 8px, bg #E8E8E8, fill #0078D4, rounded
        var progressBorder = new Border
        {
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8E8E8")),
            Margin = new Thickness(0, 0, 0, 20),
            ClipToBounds = true
        };
        var progressFillBorder = new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4")),
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        progressFillBorder.SetBinding(FrameworkElement.WidthProperty, new Binding("Progress")
        {
            Converter = new ProgressToWidthConverter(396)
        });
        progressBorder.Child = progressFillBorder;
        _progressContent.Children.Add(progressBorder);

        // Percentage text: 24px bold, #0078D4
        var percentBlock = new TextBlock
        {
            FontSize = 24,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4")),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 16)
        };
        percentBlock.SetBinding(TextBlock.TextProperty, new Binding("Progress") { StringFormat = "{}{0:F0}%" });
        _progressContent.Children.Add(percentBlock);

        // Stats: ✅ N (green) + ❌ M (red), gap 24px
        var statsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 16)
        };
        var successBlock = new TextBlock
        {
            FontSize = 14,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50")),
            Margin = new Thickness(0, 0, 24, 0)
        };
        successBlock.SetBinding(TextBlock.TextProperty, new Binding("SuccessCount") { StringFormat = "\u2705 {0}" });
        statsPanel.Children.Add(successBlock);

        var failBlock = new TextBlock
        {
            FontSize = 14,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D13438"))
        };
        failBlock.SetBinding(TextBlock.TextProperty, new Binding("FailCount") { StringFormat = "\u274C {0}" });
        statsPanel.Children.Add(failBlock);
        _progressContent.Children.Add(statsPanel);

        // Current item text: 13px gray
        var currentBlock = new TextBlock
        {
            FontSize = 13,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888888")),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 0, 24)
        };
        currentBlock.SetBinding(TextBlock.TextProperty, new Binding("CurrentItem"));
        _progressContent.Children.Add(currentBlock);

        // Cancel button: red/danger style bg #D13438, white text
        var cancelBtn = new Button
        {
            Content = "取消",
            Width = 120,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            Cursor = System.Windows.Input.Cursors.Hand,
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D13438")),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontSize = 14
        };
        cancelBtn.SetBinding(Button.CommandProperty, new Binding("CancelCommand"));
        _progressContent.Children.Add(cancelBtn);

        // === Completed content (visible after translation completes) ===
        _completedContent = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(32),
            Visibility = Visibility.Collapsed
        };

        // Title: ✅ 翻译完成！ or ⏸️ 翻译已取消
        var completedTitleBlock = new TextBlock
        {
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 16)
        };
        completedTitleBlock.SetBinding(TextBlock.TextProperty, new Binding("IsCancelled")
        {
            Converter = new CancelledToTitleConverter()
        });
        completedTitleBlock.SetBinding(TextBlock.ForegroundProperty, new Binding("IsCancelled")
        {
            Converter = new CancelledToTitleColorConverter()
        });
        _completedContent.Children.Add(completedTitleBlock);

        // Result stats: 成功 N 条，失败 M 条
        var resultBlock = new TextBlock
        {
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 24),
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555555"))
        };
        var resultBinding = new MultiBinding { StringFormat = "成功 {0} 条，失败 {1} 条" };
        resultBinding.Bindings.Add(new Binding("SuccessCount"));
        resultBinding.Bindings.Add(new Binding("FailCount"));
        resultBlock.SetBinding(TextBlock.TextProperty, resultBinding);
        _completedContent.Children.Add(resultBlock);

        // Retry button (warning/orange, only if failures > 0)
        var retryBtn = new Button
        {
            Content = "重试失败项",
            Width = 120,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            Cursor = System.Windows.Input.Cursors.Hand,
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9800")),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 10)
        };
        retryBtn.SetBinding(Button.VisibilityProperty, new Binding("FailCount")
        {
            Converter = new IntToVisibilityConverter()
        });
        retryBtn.Click += (s, e) =>
        {
            DialogResult = true;
            Close();
        };
        _completedContent.Children.Add(retryBtn);

        // Close button (primary blue)
        var closeBtn = new Button
        {
            Content = "关闭",
            Width = 120,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            Cursor = System.Windows.Input.Cursors.Hand,
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4")),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            FontSize = 14
        };
        closeBtn.Click += (s, e) => Close();
        _completedContent.Children.Add(closeBtn);

        root.Children.Add(_progressContent);
        root.Children.Add(_completedContent);
        Content = root;
    }

    private void OnTranslationCompleted()
    {
        Dispatcher.Invoke(() =>
        {
            Title = _vm.IsCancelled ? "\u23F8\uFE0F 翻译已取消" : "\u2705 翻译完成！";
            _progressContent.Visibility = Visibility.Collapsed;
            _completedContent.Visibility = Visibility.Visible;
        });
    }
}

// Converters
public class ProgressToWidthConverter : IValueConverter
{
    private readonly double _maxWidth;

    public ProgressToWidthConverter(double maxWidth) => _maxWidth = maxWidth;

    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is double d ? d / 100.0 * _maxWidth : 0.0;

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}

public class CancelledToTitleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is true ? "\u23F8\uFE0F 翻译已取消" : "\u2705 翻译完成！";

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}

public class CancelledToTitleColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is true
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9800"))
            : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50"));

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}

public class IntToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is int i && i > 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}

public class InvertBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}
