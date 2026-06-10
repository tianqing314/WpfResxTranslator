using System.Collections.Generic;
using System.Linq;

namespace WpfResxTranslator.Models;

public record LanguageDefinition(string Code, string Name);

public static class LanguageDefinitions
{
    public static readonly List<LanguageDefinition> All = new()
    {
        new("en-US", "English"),
        new("ja-JP", "日本語"),
        new("ko-KR", "한국어"),
        new("fr-FR", "Français"),
        new("de-DE", "Deutsch"),
        new("es-ES", "Español"),
        new("pt-BR", "Português"),
        new("it-IT", "Italiano"),
        new("ru-RU", "Русский"),
        new("vi-VN", "Tiếng Việt"),
        new("th-TH", "ไทย"),
        new("id-ID", "Bahasa Indonesia"),
        new("ms-MY", "Bahasa Melayu"),
        new("fil-PH", "Filipino"),
    };

    public static string GetNameByCode(string code)
        => All.FirstOrDefault(l => l.Code == code)?.Name ?? code;
}
