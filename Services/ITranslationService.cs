using System.Threading;
using System.Threading.Tasks;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Services;

public interface ITranslationService
{
    Task<string> TranslateAsync(string sourceText, string sourceLang,
        string targetLang, string modelName, string apiKey, string endpoint,
        CapitalizationContext context = CapitalizationContext.Unknown,
        CancellationToken ct = default);
    Task<bool> TestConnectionAsync(string apiKey, string endpoint,
        CancellationToken ct = default);
}
