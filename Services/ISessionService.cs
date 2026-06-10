using System.Threading.Tasks;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Services;

public interface ISessionService
{
    Task SaveAsync(string filePath, TranslationSession session);
    Task<TranslationSession?> LoadAsync(string filePath);
}
