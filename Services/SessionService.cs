using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Services;

public class SessionService : ISessionService
{
    private static readonly string SessionsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WpfResxTranslator", "sessions");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public async Task SaveAsync(string filePath, TranslationSession session)
    {
        await Task.Run(() =>
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                var json = JsonSerializer.Serialize(session, JsonOptions);
                File.WriteAllText(filePath, json);
            }
            catch { }
        });
    }

    public async Task<TranslationSession?> LoadAsync(string filePath)
    {
        return await Task.Run(() =>
        {
            try
            {
                if (!File.Exists(filePath)) return null;
                var json = File.ReadAllText(filePath);
                return JsonSerializer.Deserialize<TranslationSession>(json);
            }
            catch { }
            return null;
        });
    }
}
