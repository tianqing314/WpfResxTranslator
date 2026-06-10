using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfResxTranslator.Helpers;
using WpfResxTranslator.Models;
using WpfResxTranslator.Services;
using WpfResxTranslator.Views;

namespace WpfResxTranslator.ViewModels;

public partial class Step1ViewModel : ObservableObject
{
    private readonly ResxScannerService _scanner;
    private readonly ExcelService _excelService;

    public ObservableCollection<ResxRow> Rows { get; set; } = new();
    public List<string> ColumnNames { get; set; } = new();
    public List<string> LanguageColumns { get; set; } = new();

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private string _statusText = string.Empty;

    public HashSet<int> SelectedRowIndices { get; } = new();

    public Step1ViewModel(ResxScannerService scanner, ExcelService excelService)
    {
        _scanner = scanner;
        _excelService = excelService;
    }

    [RelayCommand]
    private async Task ScanProjectAsync()
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择项目根目录"
        };
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

        var path = dialog.SelectedPath;
        IsLoading = true;
        StatusText = "正在扫描项目...";
        try
        {
            var progress = new Progress<string>(msg => StatusText = msg);
            var result = await _scanner.ScanProjectAsync(path, progress);
            Rows.Clear();
            foreach (var row in result)
                Rows.Add(row);
            StatusText = $"扫描完成！已加载 {result.Count} 条数据";
            System.Windows.MessageBox.Show($"扫描完成！已加载 {result.Count} 条数据", "成功");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"扫描失败: {ex.Message}", "错误",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            StatusText = "扫描失败";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ImportExcelAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Excel 文件|*.xlsx;*.xls",
            Title = "选择 Excel 文件"
        };
        if (dialog.ShowDialog() != true) return;

        IsLoading = true;
        StatusText = "正在导入 Excel...";
        try
        {
            var result = await _excelService.ImportAsync(dialog.FileName);
            Rows.Clear();
            foreach (var row in result)
                Rows.Add(row);
            StatusText = $"导入成功！已加载 {result.Count} 条数据";
            System.Windows.MessageBox.Show($"导入成功！已加载 {result.Count} 条数据", "成功");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"导入失败: {ex.Message}", "错误",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            StatusText = "导入失败";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void AddColumn()
    {
        var availableLangs = LanguageDefinitions.All
            .Where(l => !LanguageColumns.Any(c => c == $".{l.Code}" || c == $"Comment.{l.Code}"))
            .ToList();

        if (!availableLangs.Any())
        {
            System.Windows.MessageBox.Show("所有语言列都已添加", "警告",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        var dialog = new AddColumnDialog(availableLangs);
        if (dialog.ShowDialog() == true && dialog.SelectedLanguage != null)
        {
            var lang = dialog.SelectedLanguage;
            LanguageColumns.Add($"Comment.{lang.Code}");
            LanguageColumns.Add($".{lang.Code}");
            ColumnNames.Add($"Comment.{lang.Code}");
            ColumnNames.Add($".{lang.Code}");
            System.Windows.MessageBox.Show($"已添加 {lang.Name} ({lang.Code}) 语言列", "成功");
        }
    }

    [RelayCommand]
    private void ApplyFirstRowToColumn(string columnName)
    {
        if (Rows.Count == 0) return;
        var firstVal = columnName switch
        {
            "Project" => Rows[0].Project,
            "File" => Rows[0].File,
            _ => ""
        };
        foreach (var row in Rows)
        {
            if (columnName == "Project") row.Project = firstVal;
            else if (columnName == "File") row.File = firstVal;
        }
        System.Windows.MessageBox.Show($"已将首行值 '{firstVal}' 应用到所有行的 {columnName} 列", "提示");
    }

    partial void OnSearchTextChanged(string value)
    {
        DebounceHelper.Debounce("search", 300, () => ApplyFilter());
    }

    private void ApplyFilter()
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            var view = CollectionViewSource.GetDefaultView(Rows);
            if (view == null) return;
            view.Filter = row =>
            {
                if (string.IsNullOrWhiteSpace(SearchText)) return true;
                var r = (ResxRow)row;
                var s = SearchText.ToLower();
                return r.Key.ToLower().Contains(s)
                    || r.ZhCN.ToLower().Contains(s)
                    || r.Project.ToLower().Contains(s)
                    || r.File.ToLower().Contains(s)
                    || r.Translations.Values.Any(v => v?.ToLower().Contains(s) == true)
                    || r.Comments.Values.Any(v => v?.ToLower().Contains(s) == true);
            };
            view.Refresh();
        });
    }

    public void ApplyUndoRedo(UndoRedoCommand cmd, bool isUndo)
    {
        if (cmd.RowIndex < 0 || cmd.RowIndex >= Rows.Count) return;
        var row = Rows[cmd.RowIndex];
        var val = isUndo ? cmd.OldValue : cmd.NewValue;

        if (cmd.ColumnName.StartsWith("Comment."))
        {
            var lang = cmd.ColumnName.Substring(8);
            row.SetComment(lang, val);
        }
        else if (cmd.ColumnName.StartsWith("."))
        {
            var lang = cmd.ColumnName.Substring(1);
            row.SetTranslation(lang, val);
        }

        OnPropertyChanged(nameof(Rows));
    }
}
