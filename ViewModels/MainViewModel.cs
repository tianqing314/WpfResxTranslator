using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfResxTranslator.Models;
using WpfResxTranslator.Views;

namespace WpfResxTranslator.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty] private int _currentStep = 1;
    [ObservableProperty] private bool _step1Done;
    [ObservableProperty] private object _currentView = null!;
    [ObservableProperty] private bool _isSettingsOpen;
    [ObservableProperty] private bool _isGlobalLoading;
    [ObservableProperty] private string _loadingText = "正在加载...";
    [ObservableProperty] private string _statusMessage = string.Empty;

    public ObservableCollection<ResxRow> Rows { get; } = new();
    public List<string> ColumnNames { get; } = new() { "Project", "File", "Key", "zh-CN" };
    public List<string> LanguageColumns { get; } = new();
    public string SourceLanguage { get; } = "zh-CN";
    public List<string> TargetLanguages { get; } = new();
    public string SelectedModel { get; set; } = "DeepSeek-V4-flash";
    public string TranslateScope { get; set; } = "all";
    public HashSet<int> SelectedRows { get; } = new();
    public Stack<UndoRedoCommand> UndoStack { get; } = new();
    public Stack<UndoRedoCommand> RedoStack { get; } = new();

    public Step1ViewModel Step1VM { get; }
    public Step2ViewModel Step2VM { get; }
    public Step3ViewModel Step3VM { get; }
    public SettingsViewModel SettingsVM { get; }

    public MainViewModel(
        Step1ViewModel step1VM,
        Step2ViewModel step2VM,
        Step3ViewModel step3VM,
        SettingsViewModel settingsVM)
    {
        Step1VM = step1VM;
        Step2VM = step2VM;
        Step3VM = step3VM;
        SettingsVM = settingsVM;

        // 共享数据
        Step1VM.Rows = Rows;
        Step1VM.LanguageColumns = LanguageColumns;
        Step1VM.ColumnNames = ColumnNames;
        Step2VM.Rows = Rows;
        Step2VM.LanguageColumns = LanguageColumns;
        Step2VM.ColumnNames = ColumnNames;
        Step2VM.TargetLanguages = TargetLanguages;
        Step3VM.Rows = Rows;
        Step3VM.LanguageColumns = LanguageColumns;
        Step3VM.ColumnNames = ColumnNames;
        Step3VM.TargetLanguages = TargetLanguages;

        UpdateStepUI();
    }

    public void Initialize(AppSettings settings)
    {
        SelectedModel = settings.DefaultModel;
        SettingsVM.Initialize(settings);
        Step2VM.LoadSettings(settings);
    }

    [RelayCommand]
    private void GoNext()
    {
        if (CurrentStep < 3)
        {
            CurrentStep++;
            if (CurrentStep == 2) Step1Done = true;
            UpdateStepUI();
        }
    }

    [RelayCommand]
    private void GoPrev()
    {
        if (CurrentStep > 1)
        {
            CurrentStep--;
            UpdateStepUI();
        }
    }

    [RelayCommand]
    private void OpenSettings() => IsSettingsOpen = true;

    [RelayCommand]
    private void CloseSettings() => IsSettingsOpen = false;

    [RelayCommand]
    private void ShowAbout()
    {
        var dialog = new AboutDialog();
        dialog.ShowDialog();
    }

    [RelayCommand]
    private void Undo() => HandleUndo();

    [RelayCommand]
    private void Redo() => HandleRedo();

    public void HandleUndo()
    {
        if (UndoStack.Count == 0) return;
        var cmd = UndoStack.Pop();
        RedoStack.Push(cmd);
        Step1VM.ApplyUndoRedo(cmd, isUndo: true);
        ShowTransientStatus("已撤销");
    }

    public void HandleRedo()
    {
        if (RedoStack.Count == 0) return;
        var cmd = RedoStack.Pop();
        UndoStack.Push(cmd);
        Step1VM.ApplyUndoRedo(cmd, isUndo: false);
        ShowTransientStatus("已重做");
    }

    private void ShowTransientStatus(string message)
    {
        StatusMessage = message;
        // 2 秒后自动清除
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) =>
        {
            StatusMessage = string.Empty;
            timer.Stop();
        };
        timer.Start();
    }

    public void HandleEscape() { }

    private void UpdateStepUI()
    {
        CurrentView = CurrentStep switch
        {
            1 => Step1VM,
            2 => Step2VM,
            3 => Step3VM,
            _ => Step1VM
        };
    }
}
