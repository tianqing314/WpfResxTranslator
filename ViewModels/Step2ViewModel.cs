using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfResxTranslator.Models;
using WpfResxTranslator.Services;
using WpfResxTranslator.Views;

namespace WpfResxTranslator.ViewModels;

public partial class Step2ViewModel : ObservableObject
{
    private readonly ITranslationService _translationService;
    private readonly SettingsService _settingsService;

    public ObservableCollection<ResxRow> Rows { get; set; } = new();
    public List<string> ColumnNames { get; set; } = new();
    public List<string> LanguageColumns { get; set; } = new();
    public List<string> TargetLanguages { get; set; } = new();

    /// <summary>当前选中的行集合（由 View 层通过 SelectionChanged 同步）。</summary>
    public HashSet<int> SelectedRowIndices { get; } = new();

    [ObservableProperty] private string _selectedModel = "DeepSeek-V4-flash";
    [ObservableProperty] private string _apiKey = string.Empty;
    [ObservableProperty] private string _endpoint = string.Empty;
    [ObservableProperty] private bool _isPasswordVisible;
    [ObservableProperty] private string _connectionStatus = "未测试";
    [ObservableProperty] private bool _translateAll = true;
    [ObservableProperty] private bool _isTranslating;
    [ObservableProperty] private bool _canStartTranslation;

    private CancellationTokenSource? _cts;
    private AppSettings _settings = new();

    /// <summary>翻译完成后触发，供 View 层刷新 DataGrid 行样式。</summary>
    public event Action? TranslationFinished;

    /// <summary>翻译进度更新时触发（每完成一条翻译调用一次），供 View 层实时刷新 DataGrid。</summary>
    public event Action? TranslationProgressChanged;

    /// <summary>目标语言列表变更后触发，供 View 层刷新标签和下拉框。</summary>
    public event Action? LanguagesChanged;

    /// <summary>当前模型可用的 Endpoint 列表。</summary>
    public ObservableCollection<string> EndpointOptions { get; } = new();

    public List<string> AvailableModels { get; } = new()
    {
        "DeepSeek-V4-flash", "DeepSeek-V4-pro", "mimo-v2.5-pro", "mimo-v2.5"
    };

    private static List<string> GetEndpointsForModel(string modelName)
    {
        if (modelName.StartsWith("DeepSeek", StringComparison.OrdinalIgnoreCase))
            return new() { "https://api.deepseek.com", "https://api.deepseek.com" };
        if (modelName.StartsWith("mimo", StringComparison.OrdinalIgnoreCase))
            return new() { "https://token-plan-cn.xiaomimimo.com/v1", "https://token-plan-cn.xiaomimimo.com/v1" };
        return new();
    }

    /// <summary>将显示用的模型名转换为 API 实际模型名。</summary>
    private static string GetApiModelName(string displayName)
    {
        // DeepSeek API 要求全小写：deepseek-v4-flash, deepseek-v4-pro
        if (displayName.StartsWith("DeepSeek", StringComparison.OrdinalIgnoreCase))
            return displayName.ToLowerInvariant();
        // mimo 模型名保持原样
        return displayName;
    }

    public Step2ViewModel(ITranslationService translationService, SettingsService settingsService)
    {
        _translationService = translationService;
        _settingsService = settingsService;

        // 从用户环境变量读取 API Key
        var envKey = Environment.GetEnvironmentVariable("API_KEY", EnvironmentVariableTarget.User)
                  ?? Environment.GetEnvironmentVariable("API_KEY", EnvironmentVariableTarget.Process)
                  ?? Environment.GetEnvironmentVariable("API_KEY", EnvironmentVariableTarget.Machine);
        if (!string.IsNullOrEmpty(envKey))
            ApiKey = envKey;
    }

    public void LoadSettings(AppSettings settings)
    {
        _settings = settings;
        SelectedModel = settings.DefaultModel;

        // 如果配置中有保存的 ApiKey，优先使用；否则保留环境变量的值
        if (_settings.Models.TryGetValue(SelectedModel, out var firstConfig)
            && !string.IsNullOrEmpty(firstConfig.ApiKey))
        {
            ApiKey = firstConfig.ApiKey;
        }

        LoadModelConfig();
    }

    private void LoadModelConfig()
    {
        // 更新 Endpoint 下拉选项
        EndpointOptions.Clear();
        var endpoints = GetEndpointsForModel(SelectedModel);
        foreach (var ep in endpoints)
            EndpointOptions.Add(ep);

        if (_settings.Models.TryGetValue(SelectedModel, out var config))
        {
            // 配置中有 ApiKey 时覆盖（优先级：配置 > 环境变量）
            if (!string.IsNullOrEmpty(config.ApiKey))
                ApiKey = config.ApiKey;
            Endpoint = !string.IsNullOrEmpty(config.Endpoint) && EndpointOptions.Contains(config.Endpoint)
                ? config.Endpoint
                : EndpointOptions.FirstOrDefault() ?? string.Empty;
            ConnectionStatus = config.Tested ? "已连接" : "未测试";
        }
        else
        {
            Endpoint = EndpointOptions.FirstOrDefault() ?? string.Empty;
            ConnectionStatus = "未测试";
        }
    }

    partial void OnSelectedModelChanged(string value)
    {
        LoadModelConfig();
    }

    partial void OnEndpointChanged(string value)
    {
        // 保存当前 Endpoint 到配置
        if (_settings.Models.TryGetValue(SelectedModel, out var config))
        {
            config.Endpoint = value;
        }
    }

    [RelayCommand]
    private void AddTargetLanguage(LanguageDefinition? lang)
    {
        if (lang == null)
        {
            System.Windows.MessageBox.Show("请先选择要添加的语言", "提示",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            return;
        }

        // 检查是否已添加
        if (TargetLanguages.Contains(lang.Code))
        {
            System.Windows.MessageBox.Show($"该语言已添加: {lang.Name} ({lang.Code})", "提示",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            return;
        }

        TargetLanguages.Add(lang.Code);
        UpdateCanStartTranslation();
        LanguagesChanged?.Invoke();
    }

    [RelayCommand]
    private void RemoveTargetLanguage(string lang)
    {
        TargetLanguages.Remove(lang);
        UpdateCanStartTranslation();
        LanguagesChanged?.Invoke();
    }

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        ConnectionStatus = "测试中...";
        try
        {
            var result = await _translationService.TestConnectionAsync(ApiKey, Endpoint);
            ConnectionStatus = result ? "已连接" : "连接失败";
            System.Windows.MessageBox.Show(result ? "连接测试成功！" : "连接测试失败",
                result ? "成功" : "错误",
                System.Windows.MessageBoxButton.OK,
                result ? System.Windows.MessageBoxImage.Information : System.Windows.MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            ConnectionStatus = "连接失败";
            System.Windows.MessageBox.Show($"连接测试失败: {ex.Message}", "错误",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task StartTranslationAsync()
    {
        if (string.IsNullOrEmpty(ApiKey))
        {
            System.Windows.MessageBox.Show("请先配置 API Key", "警告",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        if (!TargetLanguages.Any())
        {
            System.Windows.MessageBox.Show("请先添加目标语言", "警告",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        IsTranslating = true;
        _cts = new CancellationTokenSource();

        var progressVM = new TranslationProgressViewModel();
        progressVM.CancelRequested += () => _cts?.Cancel();
        var progressDialog = new TranslationProgressDialog(progressVM);
        progressDialog.Show();

        var rowsToTranslate = TranslateAll
            ? Rows.ToList()
            : Rows.Where((_, i) => SelectedRowIndices.Contains(i)).ToList();

        if (rowsToTranslate.Count == 0)
        {
            System.Windows.MessageBox.Show("没有需要翻译的行", "提示",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            IsTranslating = false;
            return;
        }

        var total = rowsToTranslate.Count * TargetLanguages.Count;
        progressVM.Total = total;

        try
        {
            using var semaphore = new SemaphoreSlim(_settings.Concurrency);
            int completed = 0, success = 0, fail = 0;

            var tasks = rowsToTranslate.SelectMany(row =>
                TargetLanguages.Select(async lang =>
                {
                    await semaphore.WaitAsync(_cts.Token);
                    try
                    {
                        Interlocked.Increment(ref completed);
                        progressVM.UpdateProgress(completed, total, success, fail,
                            $"正在翻译: ({completed}/{total}) {row.ZhCN} → .{lang}");

                        var apiModelName = GetApiModelName(SelectedModel);
                        var result = await _translationService.TranslateAsync(
                            row.ZhCN, "zh-CN", lang, apiModelName, ApiKey, Endpoint, row.CapitalizationContext, _cts.Token);

                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            row.SetTranslation(lang, result);
                            row.Translated.Add(lang);
                        });
                        Interlocked.Increment(ref success);
                        TranslationProgressChanged?.Invoke();
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[翻译失败] {row.Key} .{lang}: {ex.Message}");
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            row.SetTranslation(lang, $"[失败] {ex.Message}");
                            row.Failed.Add(lang);
                        });
                        Interlocked.Increment(ref fail);
                        TranslationProgressChanged?.Invoke();
                    }
                    finally
                    {
                        progressVM.UpdateProgress(completed, total, success, fail, string.Empty);
                        semaphore.Release();
                    }
                })).ToList();

            await Task.WhenAll(tasks);
            progressVM.OnTranslationCompleted();
        }
        catch (OperationCanceledException)
        {
            progressVM.IsCancelled = true;
            System.Windows.MessageBox.Show("翻译已取消", "警告",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
        finally
        {
            IsTranslating = false;
            TranslationFinished?.Invoke();
        }
    }

    [RelayCommand]
    private void CancelTranslation()
    {
        _cts?.Cancel();
    }

    private void UpdateCanStartTranslation()
    {
        CanStartTranslation = TargetLanguages.Any() && !string.IsNullOrEmpty(ApiKey);
    }
}
