using System;
using System.Collections.Generic;

namespace WpfResxTranslator.Models;

public class TranslationSession
{
    public List<ResxRow> Rows { get; set; } = new();
    public List<string> LanguageColumns { get; set; } = new();
    public List<string> TargetLanguages { get; set; } = new();
    public string SourceLanguage { get; set; } = "zh-CN";
    public DateTime SavedAt { get; set; } = DateTime.Now;
}
