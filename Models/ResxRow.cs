using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfResxTranslator.Models;

public partial class ResxRow : ObservableObject
{
    [ObservableProperty] private string _project = string.Empty;
    [ObservableProperty] private string _file = string.Empty;
    [ObservableProperty] private string _key = string.Empty;
    [ObservableProperty] private string _zhCN = string.Empty;

    public Dictionary<string, string> Comments { get; set; } = new();
    public Dictionary<string, string> Translations { get; set; } = new();

    public HashSet<string> Translated { get; set; } = new();
    public HashSet<string> Edited { get; set; } = new();
    public HashSet<string> Failed { get; set; } = new();

    public string GetComment(string langCode)
        => Comments.TryGetValue(langCode, out var val) ? val : string.Empty;

    public string GetTranslation(string langCode)
        => Translations.TryGetValue(langCode, out var val) ? val : string.Empty;

    public void SetComment(string langCode, string value)
        => Comments[langCode] = value;

    public void SetTranslation(string langCode, string value)
    {
        var oldVal = GetTranslation(langCode);
        Translations[langCode] = value;
        if (Translated.Contains(langCode) && oldVal != value)
            Edited.Add(langCode);
        // 通知 WPF 绑定引擎刷新 DataGrid 中对应的单元格
        OnPropertyChanged($"Translations[{langCode}]");
    }
}
