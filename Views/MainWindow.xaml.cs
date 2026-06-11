using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    private Step1Panel? _step1Panel;
    private Step2Panel? _step2Panel;
    private Step3Panel? _step3Panel;

    private static readonly SolidColorBrush PrimaryBrush      = new(Color.FromRgb(0,   120, 212));
    private static readonly SolidColorBrush GreenBrush        = new(Color.FromRgb(16,  124, 16));
    private static readonly SolidColorBrush DisabledCircleBrush = new(Color.FromRgb(232, 232, 232));
    private static readonly SolidColorBrush DisabledLabelBrush  = new(Color.FromRgb(176, 176, 176));
    private static readonly SolidColorBrush LineDefaultBrush    = new(Color.FromRgb(208, 208, 208));

    // 标题栏拖动相关
    private bool _isDragging;
    private Point _dragStartPoint;

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = _vm;

        _vm.PropertyChanged += OnViewModelPropertyChanged;

        UpdateStepIndicator(_vm.CurrentStep);
        UpdateContentPanel(_vm.CurrentStep);
        UpdateNavigationButtons(_vm.CurrentStep);
    }

    // ─── 标题栏按钮 ───

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        _vm.ShowAboutCommand.Execute(null);
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsDialog(_vm.SettingsVM) { Owner = this };
        dialog.ShowDialog();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    // ─── 标题栏拖动 + 双击最大化 ───

    private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            // 双击切换最大化/常规
            ToggleMaximize();
            return;
        }

        if (e.LeftButton == MouseButtonState.Pressed)
        {
            _isDragging = true;
            _dragStartPoint = e.GetPosition(this);
            TitleBar.CaptureMouse();
        }
    }

    private void OnTitleBarMouseUp(object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
        TitleBar.ReleaseMouseCapture();
    }

    private void OnTitleBarMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging) return;

        var currentPos = e.GetPosition(this);
        var delta = currentPos - _dragStartPoint;

        // 如果窗口最大化，先恢复再拖动
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
            // 调整位置让鼠标在合理位置
            Left = currentPos.X - ActualWidth / 2;
            Top = currentPos.Y - TitleBar.ActualHeight / 2;
            _dragStartPoint = new Point(ActualWidth / 2, TitleBar.ActualHeight / 2);
        }

        Left += delta.X;
        Top += delta.Y;
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnPrevClick(object sender, RoutedEventArgs e)
    {
        _vm.GoPrevCommand.Execute(null);
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        _vm.GoNextCommand.Execute(null);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentStep))
        {
            Dispatcher.Invoke(() =>
            {
                UpdateStepIndicator(_vm.CurrentStep);
                UpdateContentPanel(_vm.CurrentStep);
                UpdateNavigationButtons(_vm.CurrentStep);
            });
        }
    }

    private void UpdateStepIndicator(int step)
    {
        Circle1.Background = step == 1 ? PrimaryBrush : step > 1 ? GreenBrush : DisabledCircleBrush;
        Label1.Foreground  = step == 1 ? PrimaryBrush : step > 1 ? (Brush)GreenBrush : DisabledLabelBrush;
        Label1.FontWeight  = step == 1 ? FontWeights.Bold : FontWeights.Normal;
        Ring1.Visibility   = step == 1 ? Visibility.Visible : Visibility.Collapsed;

        Circle2.Background = step == 2 ? PrimaryBrush : step > 2 ? GreenBrush : DisabledCircleBrush;
        Label2.Foreground  = step == 2 ? PrimaryBrush : step > 2 ? (Brush)GreenBrush : DisabledLabelBrush;
        Label2.FontWeight  = step == 2 ? FontWeights.Bold : FontWeights.Normal;
        Ring2.Visibility   = step == 2 ? Visibility.Visible : Visibility.Collapsed;

        Circle3.Background = step == 3 ? PrimaryBrush : DisabledCircleBrush;
        Label3.Foreground  = step == 3 ? PrimaryBrush : DisabledLabelBrush;
        Label3.FontWeight  = step == 3 ? FontWeights.Bold : FontWeights.Normal;
        Ring3.Visibility   = step == 3 ? Visibility.Visible : Visibility.Collapsed;

        Line1.Background = step >= 2 ? GreenBrush : LineDefaultBrush;
        Line2.Background = step >= 3 ? GreenBrush : LineDefaultBrush;

        NavCircle1.Background = step == 1 ? PrimaryBrush : step > 1 ? GreenBrush : DisabledCircleBrush;
        NavCircle2.Background = step == 2 ? PrimaryBrush : step > 2 ? GreenBrush : DisabledCircleBrush;
        NavCircle3.Background = step == 3 ? PrimaryBrush : DisabledCircleBrush;
    }

    private void UpdateContentPanel(int step)
    {
        ContentHost.Children.Clear();

        switch (step)
        {
            case 1:
                _step1Panel ??= new Step1Panel(_vm.Step1VM);
                ContentHost.Children.Add(_step1Panel);
                break;
            case 2:
                _step2Panel ??= new Step2Panel(_vm.Step2VM);
                ContentHost.Children.Add(_step2Panel);
                break;
            case 3:
                _step3Panel ??= new Step3Panel(_vm.Step3VM);
                ContentHost.Children.Add(_step3Panel);
                break;
        }
    }

    private void UpdateNavigationButtons(int step)
    {
        PrevBtn.IsEnabled = step > 1;

        if (step == 3)
        {
            NextBtnText.Text = "完成";
            NextBtnIcon.Text = "\uE73E"; // CheckMark
            NextBtn.Style = (Style)FindResource("SuccessButton");
        }
        else
        {
            NextBtnText.Text = "下一步";
            NextBtnIcon.Text = "\uE76C"; // ChevronRight
            NextBtn.Style = (Style)FindResource("PrimaryButton");
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _vm.PropertyChanged -= OnViewModelPropertyChanged;
        base.OnClosed(e);
    }
}
