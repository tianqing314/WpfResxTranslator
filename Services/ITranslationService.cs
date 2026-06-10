using System.Threading;
using System.Threading.Tasks;

namespace WpfResxTranslator.Services;

public interface ITranslationService
{
    Task<string> TranslateAsync(string sourceText, string sourceLang,
        string targetLang, string modelName, string apiKey, string endpoint,
        CancellationToken ct = default);
    Task<bool> TestConnectionAsync(string apiKey, string endpoint,
        CancellationToken ct = default);
}
