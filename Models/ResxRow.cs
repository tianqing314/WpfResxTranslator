using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfResxTranslator.Models;

/// <summary>
/// 大小写上下文枚举
/// </summary>
public enum CapitalizationContext
{
    /// <summary>未知上下文</summary>
    Unknown,
    /// <summary>句子开头</summary>
    SentenceStart,
    /// <summary>句子中间</summary>
    SentenceMiddle,
    /// <summary>UI标签（如按钮文本、标题等）</summary>
    UILabel,
    /// <summary>全大写</summary>
    AllCaps,
    /// <summary>全小写</summary>
    AllLower
}

public partial class ResxRow : ObservableObject
{
    [ObservableProperty] private string _project = string.Empty;
    [ObservableProperty] private string _file = string.Empty;
    [ObservableProperty] private string _key = string.Empty;
    [ObservableProperty] private string _zhCN = string.Empty;
    [ObservableProperty] private CapitalizationContext _capitalizationContext = CapitalizationContext.Unknown;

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
