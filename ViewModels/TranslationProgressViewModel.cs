using System;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WpfResxTranslator.ViewModels;

public partial class TranslationProgressViewModel : ObservableObject
{
    [ObservableProperty] private double _progress;
    [ObservableProperty] private int _successCount;
    [ObservableProperty] private int _failCount;
    [ObservableProperty] private int _completed;
    [ObservableProperty] private int _total;
    [ObservableProperty] private string _currentItem = "准备中...";
    [ObservableProperty] private bool _isCancelled;
    [ObservableProperty] private bool _isCompleted;

    public event Action? TranslationCompleted;
    public event Action? CancelRequested;

    public void OnTranslationCompleted() => TranslationCompleted?.Invoke();

    [RelayCommand]
    private void Cancel()
    {
        IsCancelled = true;
        CancelRequested?.Invoke();
    }

    public void UpdateProgress(int completed, int total, int success, int fail, string currentItem)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            Completed = completed;
            Total = total;
            Progress = total > 0 ? (double)completed / total * 100 : 0;
            SuccessCount = success;
            FailCount = fail;
            if (!string.IsNullOrEmpty(currentItem))
                CurrentItem = currentItem;
        });
    }
}
