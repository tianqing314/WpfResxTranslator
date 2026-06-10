using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfResxTranslator.Models;
using WpfResxTranslator.Services;

namespace WpfResxTranslator.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly ITranslationService _translationService;
    private AppSettings _settings = new();

    public ObservableCollection<ModelConfigViewModel> Models { get; } = new();

    [ObservableProperty] private string _defaultSourceLang = "zh-CN";
    [ObservableProperty] private List<string> _defaultTargetLangs = new() { "en-US" };
    [ObservableProperty] private string _defaultModel = "DeepSeek-V4-flash";
    [ObservableProperty] private int _concurrency = 3;

    public List<string> AvailableModels { get; } = new()
    {
        "DeepSeek-V4-flash", "DeepSeek-V4-pro", "mimo-v2.5-pro", "mimo-v2.5"
    };

    public SettingsViewModel(SettingsService settingsService, ITranslationService translationService)
    {
        _settingsService = settingsService;
        _translationService = translationService;
    }

    public void Initialize(AppSettings settings)
    {
        _settings = settings;
        DefaultSourceLang = settings.DefaultSourceLang;
        DefaultTargetLangs = settings.DefaultTargetLangs;
        DefaultModel = settings.DefaultModel;
        Concurrency = settings.Concurrency;

        Models.Clear();
        foreach (var kvp in settings.Models)
        {
            Models.Add(new ModelConfigViewModel(kvp.Key, kvp.Value, _translationService));
        }
    }

    [RelayCommand]
    private void Save()
    {
        _settings.DefaultSourceLang = DefaultSourceLang;
        _settings.DefaultTargetLangs = DefaultTargetLangs;
        _settings.DefaultModel = DefaultModel;
        _settings.Concurrency = Concurrency;

        _settings.Models.Clear();
        foreach (var m in Models)
        {
            _settings.Models[m.ModelName] = new ModelConfig
            {
                ApiKey = m.ApiKey,
                Endpoint = m.Endpoint,
                Tested = m.IsConnected
            };
        }

        _settingsService.Save(_settings);
        System.Windows.MessageBox.Show("设置已保存", "提示");
    }

    [RelayCommand]
    private void ResetDefaults()
    {
        _settingsService.ResetToDefaults();
        _settings = new AppSettings();
        Initialize(_settings);
        System.Windows.MessageBox.Show("已重置为默认设置", "提示");
    }
}

public partial class ModelConfigViewModel : ObservableObject
{
    private readonly ITranslationService _translationService;

    public string ModelName { get; }

    [ObservableProperty] private string _apiKey = string.Empty;
    [ObservableProperty] private string _endpoint = string.Empty;
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private bool _isTesting;
    [ObservableProperty] private bool _isPasswordVisible;

    public ModelConfigViewModel(string name, ModelConfig config, ITranslationService translationService)
    {
        ModelName = name;
        ApiKey = config.ApiKey;
        Endpoint = config.Endpoint;
        IsConnected = config.Tested;
        _translationService = translationService;
    }

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        IsTesting = true;
        try
        {
            var result = await _translationService.TestConnectionAsync(ApiKey, Endpoint);
            IsConnected = result;
            System.Windows.MessageBox.Show(result ? $"{ModelName}: 连接成功" : $"{ModelName}: 连接失败",
                result ? "成功" : "错误",
                System.Windows.MessageBoxButton.OK,
                result ? System.Windows.MessageBoxImage.Information : System.Windows.MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            IsConnected = false;
            System.Windows.MessageBox.Show($"{ModelName}: 连接失败 - {ex.Message}", "错误",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsTesting = false;
        }
    }

    [RelayCommand]
    private void TogglePasswordVisibility() => IsPasswordVisible = !IsPasswordVisible;
}
