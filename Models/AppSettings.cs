using System.Collections.Generic;

namespace WpfResxTranslator.Models;

public class AppSettings
{
    public Dictionary<string, ModelConfig> Models { get; set; } = new()
    {
        ["DeepSeek-V4-flash"] = new() { Endpoint = "https://api.deepseek.com/v1" },
        ["DeepSeek-V4-pro"] = new() { Endpoint = "https://api.deepseek.com/v1" },
        ["mimo-v2.5-pro"] = new(),
        ["mimo-v2.5"] = new(),
    };
    public string DefaultSourceLang { get; set; } = "zh-CN";
    public List<string> DefaultTargetLangs { get; set; } = new() { "en-US" };
    public string DefaultModel { get; set; } = "DeepSeek-V4-flash";
    public int Concurrency { get; set; } = 3;
}
