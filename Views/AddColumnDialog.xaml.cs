using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Views;

public partial class AddColumnDialog : Window
{
    private readonly List<LanguageDefinition> _languages;

    public LanguageDefinition? SelectedLanguage { get; private set; }

    public AddColumnDialog(List<LanguageDefinition> availableLanguages, string title = "添加语言列")
    {
        InitializeComponent();
        Title = title;

        _languages = availableLanguages;
        foreach (var lang in _languages)
            LangList.Items.Add(lang);

        if (LangList.Items.Count > 0)
            LangList.SelectedIndex = 0;

        UpdatePreview();
    }

    // ─── 拖动标题栏移动窗口 ───
    private void OnHeaderMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();

    private void UpdatePreview()
    {
        if (LangList.SelectedItem is LanguageDefinition lang)
        {
            PreviewText.Text = $"{lang.Name} ({lang.Code}) → .{lang.Code}, Comment.{lang.Code}";
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        SelectedLanguage = LangList.SelectedItem as LanguageDefinition;
        DialogResult = true;
        Close();
    }
}
