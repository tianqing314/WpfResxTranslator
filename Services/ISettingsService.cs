using WpfResxTranslator.Models;

namespace WpfResxTranslator.Services;

public interface ISettingsService
{
    AppSettings Load();
    void Save(AppSettings settings);
    void ResetToDefaults();
}
