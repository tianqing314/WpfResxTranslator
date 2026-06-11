using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Resources;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfResxTranslator.Models;
using WpfResxTranslator.Services;

namespace WpfResxTranslator.ViewModels;

public partial class Step3ViewModel : ObservableObject
{
    private readonly ExcelService _excelService;
    private readonly SessionService _sessionService;

    public ObservableCollection<ResxRow> Rows { get; set; } = new();
    public List<string> ColumnNames { get; set; } = new();
    public List<string> LanguageColumns { get; set; } = new();
    public List<string> TargetLanguages { get; set; } = new();

    [ObservableProperty] private int _totalRows;
    [ObservableProperty] private int _translatedCount;

    public Step3ViewModel(ExcelService excelService, SessionService sessionService)
    {
        _excelService = excelService;
        _sessionService = sessionService;
    }

    public void RefreshStats()
    {
        TotalRows = Rows.Count;
        TranslatedCount = Rows.Count(r => TargetLanguages.Any(l => r.Translated.Contains(l)));
    }

    [RelayCommand]
    private async Task ExportExcelAsync()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Excel 文件|*.xlsx",
            DefaultExt = ".xlsx",
            FileName = "translations"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var allCols = new List<string>(ColumnNames);
            await _excelService.ExportAsync(dialog.FileName, Rows.ToList(), allCols);
            System.Windows.MessageBox.Show("导出 Excel 成功！", "成功");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"导出失败: {ex.Message}", "错误",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task ExportResxAsync()
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择 ResX 导出目录"
        };
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

        try
        {
            foreach (var lang in TargetLanguages)
            {
                var filePath = Path.Combine(dialog.SelectedPath, $"Resource.{lang}.resx");
                using var writer = new ResXResourceWriter(filePath);
                foreach (var row in Rows)
                {
                    var translation = row.GetTranslation(lang);
                    if (!string.IsNullOrEmpty(translation))
                    {
                        writer.AddResource(row.Key, translation);
                    }
                }
                writer.Generate();
            }
            System.Windows.MessageBox.Show($"导出 ResX 成功！", "成功");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"导出失败: {ex.Message}", "错误",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task SaveSessionAsync()
    {
        var sessionsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WpfResxTranslator", "sessions");
        var filePath = Path.Combine(sessionsDir, $"{DateTime.Now:yyyyMMdd_HHmmss}.json");

        var session = new TranslationSession
        {
            Rows = Rows.ToList(),
            LanguageColumns = LanguageColumns.ToList(),
            TargetLanguages = TargetLanguages.ToList(),
            SourceLanguage = "zh-CN"
        };
        await _sessionService.SaveAsync(filePath, session);
        System.Windows.MessageBox.Show("会话已保存", "成功");
    }

    [RelayCommand]
    private async Task LoadSessionAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "JSON 文件|*.json",
            Title = "选择会话文件"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var session = await _sessionService.LoadAsync(dialog.FileName);
            if (session == null)
            {
                System.Windows.MessageBox.Show("没有找到保存的会话", "警告",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            Rows.Clear();
            foreach (var row in session.Rows)
                Rows.Add(row);

            LanguageColumns.Clear();
            foreach (var col in session.LanguageColumns)
                LanguageColumns.Add(col);

            TargetLanguages.Clear();
            foreach (var lang in session.TargetLanguages)
                TargetLanguages.Add(lang);

            ColumnNames.Clear();
            ColumnNames.AddRange(new[] { "Project", "File", "Key", "zh-CN" });
            ColumnNames.AddRange(session.LanguageColumns);

            RefreshStats();
            System.Windows.MessageBox.Show("会话已恢复", "成功");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"加载失败: {ex.Message}", "错误",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }
}
