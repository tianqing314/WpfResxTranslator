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

    public List<string> AvailableModels { get; } = new()
    {
        "DeepSeek-V4-flash", "DeepSeek-V4-pro", "mimo-v2.5-pro", "mimo-v2.5"
    };

    public Step2ViewModel(ITranslationService translationService, SettingsService settingsService)
    {
        _translationService = translationService;
        _settingsService = settingsService;
    }

    public void LoadSettings(AppSettings settings)
    {
        _settings = settings;
        SelectedModel = settings.DefaultModel;
        LoadModelConfig();
    }

    private void LoadModelConfig()
    {
        if (_settings.Models.TryGetValue(SelectedModel, out var config))
        {
            ApiKey = config.ApiKey;
            Endpoint = config.Endpoint;
            ConnectionStatus = config.Tested ? "已连接" : "未测试";
        }
    }

    partial void OnSelectedModelChanged(string value)
    {
        LoadModelConfig();
    }

    [RelayCommand]
    private void AddTargetLanguage()
    {
        var availableLangs = LanguageDefinitions.All
            .Where(l => LanguageColumns.Any(c => c == $".{l.Code}"))
            .Where(l => !TargetLanguages.Contains(l.Code))
            .ToList();

        if (!availableLangs.Any())
        {
            System.Windows.MessageBox.Show("没有可添加的语言", "警告",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        var dialog = new AddColumnDialog(availableLangs, "选择目标语言");
        if (dialog.ShowDialog() == true && dialog.SelectedLanguage != null)
        {
            if (!TargetLanguages.Contains(dialog.SelectedLanguage.Code))
            {
                TargetLanguages.Add(dialog.SelectedLanguage.Code);
                UpdateCanStartTranslation();
                System.Windows.MessageBox.Show($"已添加目标语言: {dialog.SelectedLanguage.Name}", "成功");
            }
        }
    }

    [RelayCommand]
    private void RemoveTargetLanguage(string lang)
    {
        TargetLanguages.Remove(lang);
        UpdateCanStartTranslation();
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

                        var result = await _translationService.TranslateAsync(
                            row.ZhCN, "zh-CN", lang, SelectedModel, ApiKey, Endpoint, _cts.Token);

                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            row.SetTranslation(lang, result);
                            row.Translated.Add(lang);
                        });
                        Interlocked.Increment(ref success);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception)
                    {
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            row.Failed.Add(lang);
                        });
                        Interlocked.Increment(ref fail);
                    }
                    finally
                    {
                        progressVM.UpdateProgress(completed, total, success, fail, string.Empty);
                        semaphore.Release();
                    }
                })).ToList();

            await Task.WhenAll(tasks);
            progressVM.OnTranslationCompleted();
            System.Windows.MessageBox.Show($"翻译完成！成功 {success} 条", "成功");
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
