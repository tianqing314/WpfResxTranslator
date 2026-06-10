using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;
using System.Linq;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Views;

public class AddColumnDialog : Window
{
    private readonly ComboBox _langList;
    private readonly List<LanguageDefinition> _languages;

    public LanguageDefinition? SelectedLanguage { get; private set; }

    public AddColumnDialog(List<LanguageDefinition> availableLanguages, string title = "添加语言列")
    {
        _languages = availableLanguages;

        Title = title;
        Width = 400;
        Height = 220;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;

        var mainStack = new StackPanel { Margin = new Thickness(20) };

        // Label
        mainStack.Children.Add(new TextBlock
        {
            Text = "选择语言：",
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 8),
            Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51))
        });

        // ComboBox
        _langList = new ComboBox
        {
            FontSize = 14,
            Margin = new Thickness(0, 0, 0, 12),
            DisplayMemberPath = "Name"
        };
        foreach (var lang in _languages)
        {
            _langList.Items.Add(lang);
        }
        if (_langList.Items.Count > 0)
            _langList.SelectedIndex = 0;
        _langList.SelectionChanged += OnSelectionChanged;
        mainStack.Children.Add(_langList);

        // Preview
        var previewLabel = new TextBlock
        {
            Text = "预览：",
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 4),
            Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100))
        };
        mainStack.Children.Add(previewLabel);

        var previewText = new TextBlock
        {
            FontSize = 13,
            Margin = new Thickness(0, 0, 0, 16),
            Foreground = new SolidColorBrush(Color.FromRgb(0, 120, 212))
        };
        _langList.Tag = previewText;
        UpdatePreview();
        mainStack.Children.Add(previewText);

        // Buttons
        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var cancelBtn = new Button
        {
            Content = "取消",
            Padding = new Thickness(20, 6, 20, 6),
            Margin = new Thickness(0, 0, 8, 0)
        };
        cancelBtn.Click += Cancel_Click;
        btnPanel.Children.Add(cancelBtn);

        var confirmBtn = new Button
        {
            Content = "确定",
            Padding = new Thickness(20, 6, 20, 6),
            Background = new SolidColorBrush(Color.FromRgb(0, 120, 212)),
            Foreground = Brushes.White,
            FontWeight = FontWeights.SemiBold
        };
        confirmBtn.Click += Confirm_Click;
        btnPanel.Children.Add(confirmBtn);

        mainStack.Children.Add(btnPanel);

        Content = mainStack;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_langList.SelectedItem is LanguageDefinition lang && _langList.Tag is TextBlock preview)
        {
            preview.Text = $"{lang.Name} ({lang.Code}) → .{lang.Code}, Comment.{lang.Code}";
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        SelectedLanguage = _langList.SelectedItem as LanguageDefinition;
        DialogResult = true;
        Close();
    }
}
