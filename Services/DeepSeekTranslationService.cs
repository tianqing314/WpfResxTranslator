using System;
using System.Net;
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
        const int maxRetries = 3;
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

        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{endpoint}/chat/completions");
                request.Headers.Add("Authorization", $"Bearer {apiKey}");
                request.Content = JsonContent.Create(requestBody);

                using var response = await _httpClient.SendAsync(request, ct);

                // 对可重试的状态码进行重试
                if (response.StatusCode is HttpStatusCode.TooManyRequests
                    or HttpStatusCode.ServiceUnavailable
                    or HttpStatusCode.GatewayTimeout
                    or HttpStatusCode.RequestTimeout)
                {
                    if (attempt < maxRetries)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt + 1)), ct);
                        continue;
                    }
                }

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync(ct);
                    throw new HttpRequestException(
                        $"API 返回 {(int)response.StatusCode} {response.StatusCode}: {errorBody}");
                }

                var json = await response.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(json);
                var result = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? string.Empty;

                return result.Trim();
            }
            catch (OperationCanceledException) { throw; }
            catch (HttpRequestException) when (attempt < maxRetries)
            {
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt + 1)), ct);
            }
        }

        throw new InvalidOperationException("翻译请求在多次重试后仍然失败");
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
