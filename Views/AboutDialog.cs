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

public class AboutDialog : Window
{
    public AboutDialog()
    {
        Title = "关于 WPF ResX 多语言翻译器";
        Width = 520;
        Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;

        var scrollViewer = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };

        var root = new StackPanel { Margin = new Thickness(24) };

        // === App header: icon + title + version, bg #F0F4F8, rounded ===
        var headerBorder = new Border
        {
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F4F8")),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16),
            Margin = new Thickness(0, 0, 0, 16)
        };
        var headerStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        // Icon
        var iconBlock = new TextBlock
        {
            Text = "\uD83C\uDF10", // 🌐
            FontSize = 32,
            Foreground = Brushes.Blue,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0)
        };
        headerStack.Children.Add(iconBlock);
        // Title + version vertical
        var titleVersionStack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center
        };
        var titleBlock = new TextBlock
        {
            Text = "WPF ResX 多语言翻译器",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333"))
        };
        titleVersionStack.Children.Add(titleBlock);
        var versionBlock = new TextBlock
        {
            Text = "版本 1.0.0",
            FontSize = 12,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#888888")),
            Margin = new Thickness(0, 2, 0, 0)
        };
        titleVersionStack.Children.Add(versionBlock);
        headerStack.Children.Add(titleVersionStack);
        headerBorder.Child = headerStack;
        root.Children.Add(headerBorder);

        // === Description paragraph ===
        var descBlock = new TextBlock
        {
            Text = "本工具用于 WPF 项目的多语言资源文件（.resx）管理，支持扫描项目中的中文文本、导入导出 Excel、调用 AI 模型进行批量翻译。",
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555555")),
            Margin = new Thickness(0, 0, 0, 20),
            LineHeight = 22
        };
        root.Children.Add(descBlock);

        // === Section: 使用说明 ===
        var usageHeader = new TextBlock
        {
            Text = "\uD83D\uDCD6 使用说明",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333")),
            Margin = new Thickness(0, 0, 0, 10)
        };
        root.Children.Add(usageHeader);

        var steps = new[]
        {
            "数据准备：点击「扫描项目」自动识别 .resx 中的中文文本，或「导入 Excel」加载已有翻译文件。",
            "添加语言列：在表格上方点击「＋添加列」，从下拉框选择目标语言，自动添加 Comment 列和翻译列。",
            "翻译配置：进入 Step 2，选择目标语言和翻译模型，配置 API Key 后点击「开始翻译」。",
            "编辑校对：支持双击单元格直接编辑翻译内容，Ctrl+Z 撤销、Ctrl+Y 重做。",
            "导出结果：进入 Step 3，可导出为 Excel 文件或按语言拆分为独立 .resx 文件。"
        };

        for (int i = 0; i < steps.Length; i++)
        {
            var stepPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var numBlock = new TextBlock
            {
                Text = $"{i + 1}.",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0078D4")),
                Margin = new Thickness(4, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            stepPanel.Children.Add(numBlock);
            var stepText = new TextBlock
            {
                Text = steps[i],
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555555")),
                LineHeight = 22
            };
            stepPanel.Children.Add(stepText);
            root.Children.Add(stepPanel);
        }

        // === Section: 快捷键 ===
        var shortcutHeader = new TextBlock
        {
            Text = "\u2328\uFE0F 快捷键",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333")),
            Margin = new Thickness(0, 20, 0, 10)
        };
        root.Children.Add(shortcutHeader);

        // Shortcut table
        var shortcuts = new[]
        {
            ("Ctrl+Z", "撤销编辑"),
            ("Ctrl+Y", "重做编辑"),
            ("↑↓←→", "单元格间导航"),
            ("Enter", "下一行 / 确认编辑"),
            ("Shift+Click", "选择连续多行")
        };

        var tableBorder = new Border
        {
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Margin = new Thickness(0, 0, 0, 20)
        };
        var table = new Grid();
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        for (int i = 0; i < shortcuts.Length; i++)
        {
            table.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var keyBorder = new Border
            {
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
                BorderThickness = new Thickness(0, 0, 1, i < shortcuts.Length - 1 ? 1 : 0),
                Padding = new Thickness(10, 6, 10, 6),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8F8F8"))
            };
            var keyText = new TextBlock
            {
                Text = shortcuts[i].Item1,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333"))
            };
            keyBorder.Child = keyText;
            Grid.SetRow(keyBorder, i);
            Grid.SetColumn(keyBorder, 0);
            table.Children.Add(keyBorder);

            var descBorder = new Border
            {
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
                BorderThickness = new Thickness(0, 0, 0, i < shortcuts.Length - 1 ? 1 : 0),
                Padding = new Thickness(10, 6, 10, 6)
            };
            var descText = new TextBlock
            {
                Text = shortcuts[i].Item2,
                FontSize = 13,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#555555"))
            };
            descBorder.Child = descText;
            Grid.SetRow(descBorder, i);
            Grid.SetColumn(descBorder, 1);
            table.Children.Add(descBorder);
        }

        tableBorder.Child = table;
        root.Children.Add(tableBorder);

        // === Footer ===
        var footerBlock = new TextBlock
        {
            Text = "\u00A9 2024 WPF ResX Translator",
            FontSize = 12,
            Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#999999")),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 20)
        };
        root.Children.Add(footerBlock);

        // === Close button ===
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
        root.Children.Add(closeBtn);

        scrollViewer.Content = root;
        Content = scrollViewer;
    }
}
