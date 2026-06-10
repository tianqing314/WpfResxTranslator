using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Services;

public class DeepSeekTranslationService : ITranslationService
{
    private readonly HttpClient _httpClient;

    public DeepSeekTranslationService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> TranslateAsync(string sourceText, string sourceLang,
        string targetLang, string modelName, string apiKey, string endpoint,
        CancellationToken ct = default)
    {
        var targetLangName = LanguageDefinitions.GetNameByCode(targetLang);
        var requestBody = new
        {
            model = modelName,
            messages = new[]
            {
                new { role = "system", content = $"You are a professional translator. Translate the following text from {sourceLang} to {targetLangName} ({targetLang}). Only return the translated text, nothing else." },
                new { role = "user", content = sourceText }
            },
            temperature = 0.3
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{endpoint}/chat/completions");
        request.Headers.Add("Authorization", $"Bearer {apiKey}");
        request.Content = JsonContent.Create(requestBody);

        using var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var result = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;

        return result.Trim();
    }

    public async Task<bool> TestConnectionAsync(string apiKey, string endpoint,
        CancellationToken ct = default)
    {
        try
        {
            var requestBody = new
            {
                model = "deepseek-chat",
                messages = new[]
                {
                    new { role = "user", content = "Hi" }
                },
                max_tokens = 5
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, $"{endpoint}/chat/completions");
            request.Headers.Add("Authorization", $"Bearer {apiKey}");
            request.Content = JsonContent.Create(requestBody);

            using var response = await _httpClient.SendAsync(request, ct);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
