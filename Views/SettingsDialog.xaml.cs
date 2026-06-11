using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using WpfResxTranslator.Models;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

public partial class SettingsDialog : Window
{
    private readonly SettingsViewModel _vm;
    private bool _initialSelectionApplied;
    private bool _isClosing;

    public SettingsDialog(SettingsViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;

        InitTargetLanguageList();

        // 覆盖到 Owner 窗口范围（全屏透明蒙版）
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Owner != null)
        {
            Left = Owner.Left;
            Top = Owner.Top;
            Width = Owner.ActualWidth;
            Height = Owner.ActualHeight;
            WindowState = Owner.WindowState;
        }
    }

    /// <summary>
    /// 初始化目标语言多选列表（来自 LanguageDefinitions），
    /// 并根据 _vm.DefaultTargetLangs 预选。
    /// </summary>
    private void InitTargetLanguageList()
    {
        TargetLangList.Items.Clear();
        foreach (var lang in LanguageDefinitions.All)
        {
            TargetLangList.Items.Add(new ListBoxItem
            {
                Content = $"{lang.Name} ({lang.Code})",
                Tag = lang.Code
            });
        }

        // 在 Loaded 时再设置 selection，避免事件触发覆盖 VM
        Loaded += (s, e) =>
        {
            if (_initialSelectionApplied) return;
            _initialSelectionApplied = true;
            foreach (ListBoxItem item in TargetLangList.Items)
            {
                if (item.Tag is string code && _vm.DefaultTargetLangs.Contains(code))
                    item.IsSelected = true;
            }
        };
    }

    private void OnTargetLangSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initialSelectionApplied) return;

        var selected = new List<string>();
        foreach (var item in TargetLangList.SelectedItems)
        {
            if (item is ListBoxItem lbi && lbi.Tag is string code)
                selected.Add(code);
        }
        _vm.DefaultTargetLangs = selected;
    }

    /// <summary>PasswordBox 加载时同步 ViewModel 中已有的 ApiKey。</summary>
    private void OnPasswordBoxLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox pb && pb.Tag is ModelConfigViewModel vm
            && !string.IsNullOrEmpty(vm.ApiKey) && pb.Password != vm.ApiKey)
        {
            pb.Password = vm.ApiKey;
        }
    }

    /// <summary>密码改变时同步到 ViewModel。</summary>
    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox pb && pb.Tag is ModelConfigViewModel vm)
        {
            vm.ApiKey = pb.Password;
        }
    }

    /// <summary>切换 API Key 显示/隐藏。</summary>
    private void OnTogglePasswordClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not PasswordBox pwdBox) return;

        // 找到同级 ApiKeyTextBox（结构：StackPanel{ PasswordBox, TextBox, Button }）
        if (pwdBox.Parent is not StackPanel sp) return;
        TextBox? tb = null;
        foreach (var child in sp.Children)
        {
            if (child is TextBox t) { tb = t; break; }
        }
        if (tb == null) return;

        if (pwdBox.Visibility == Visibility.Visible)
        {
            tb.Text = pwdBox.Password;
            pwdBox.Visibility = Visibility.Collapsed;
            tb.Visibility = Visibility.Visible;
        }
        else
        {
            pwdBox.Password = tb.Text;
            tb.Visibility = Visibility.Collapsed;
            pwdBox.Visibility = Visibility.Visible;
        }
    }

    private void OnConcurrencyTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
    {
        if (!char.IsDigit(e.Text, 0))
            e.Handled = true;
    }

    private void OnConcurrencyLostFocus(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(ConcurrencyBox.Text, out int val))
            _vm.Concurrency = Math.Clamp(val, 1, 10);
        else
            _vm.Concurrency = 3;
    }

    private void OnMaskClick(object sender, MouseButtonEventArgs e) => CloseWithAnimation();

    private void OnCloseClick(object sender, RoutedEventArgs e) => CloseWithAnimation();

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (_vm.SaveCommand.CanExecute(null))
            _vm.SaveCommand.Execute(null);
        CloseWithAnimation();
    }

    private void CloseWithAnimation()
    {
        if (_isClosing) return;
        _isClosing = true;

        var slideOut = new DoubleAnimation
        {
            From = 0,
            To = 480,
            Duration = TimeSpan.FromMilliseconds(220),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        var fadeOut = new DoubleAnimation
        {
            From = 1,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(220)
        };
        slideOut.Completed += (_, _) => Close();
        PanelTransform.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, slideOut);
        MaskBorder.BeginAnimation(OpacityProperty, fadeOut);
    }
}
