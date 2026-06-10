using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

public class MainWindow : Window
{
    private readonly MainViewModel _vm;

    // Step indicator circles & labels
    private readonly Border _circle1;
    private readonly Border _circle2;
    private readonly Border _circle3;
    private readonly TextBlock _label1;
    private readonly TextBlock _label2;
    private readonly TextBlock _label3;
    private readonly Border _line1;
    private readonly Border _line2;

    // Bottom nav circles
    private readonly Border _navCircle1;
    private readonly Border _navCircle2;
    private readonly Border _navCircle3;

    private readonly Button _prevBtn;
    private readonly Button _nextBtn;

    private readonly Border _contentBorder;

    private Step1Panel? _step1Panel;
    private Step2Panel? _step2Panel;
    private Step3Panel? _step3Panel;

    private static readonly SolidColorBrush PrimaryBrush = new(Color.FromRgb(0, 120, 212));   // #0078D4
    private static readonly SolidColorBrush GreenBrush = new(Color.FromRgb(16, 124, 16));      // #107C10
    private static readonly SolidColorBrush DisabledCircleBrush = new(Color.FromRgb(232, 232, 232)); // #E8E8E8
    private static readonly SolidColorBrush DisabledLabelBrush = new(Color.FromRgb(176, 176, 176));  // #B0B0B0
    private static readonly SolidColorBrush LineDefaultBrush = new(Color.FromRgb(208, 208, 208));    // #D0D0D0
    private static readonly SolidColorBrush LightBgBrush = new(Color.FromRgb(245, 245, 245));       // #F5F5F5
    private static readonly SolidColorBrush BorderBrush2 = new(Color.FromRgb(224, 224, 224));       // #E0E0E0
    private static readonly SolidColorBrush WhiteBrush = new(Color.FromRgb(255, 255, 255));

    private static readonly FontFamily AppFontFamily = new("Segoe UI, Microsoft YaHei");

    public MainWindow(MainViewModel vm)
    {
        _vm = vm;

        Title = "WPF ResX 多语言翻译器";
        Width = 1280;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = AppFontFamily;
        Background = WhiteBrush;

        var rootGrid = new Grid();
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) });

        // ── Row 0: Header ──
        var headerBorder = new Border
        {
            Background = WhiteBrush,
            BorderBrush = BorderBrush2,
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        var headerDock = new DockPanel
        {
            Margin = new Thickness(20, 0, 16, 0),
            LastChildFill = false
        };

        // Left: Title with icon
        var titlePanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        var iconText = new TextBlock
        {
            Text = "\uD83C\uDF10", // 🌐
            FontSize = 20,
            Foreground = PrimaryBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        titlePanel.Children.Add(iconText);
        var titleText = new TextBlock
        {
            Text = "WPF ResX 多语言翻译器",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
            VerticalAlignment = VerticalAlignment.Center
        };
        titlePanel.Children.Add(titleText);
        DockPanel.SetDock(titlePanel, Dock.Left);
        headerDock.Children.Add(titlePanel);

        // Right: Icon buttons
        var headerRightPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        DockPanel.SetDock(headerRightPanel, Dock.Right);

        var aboutBtn = CreateHeaderIconButton("\u2139", "关于"); // ℹ
        aboutBtn.Click += (s, e) => _vm.ShowAboutCommand.Execute(null);
        headerRightPanel.Children.Add(aboutBtn);

        var settingsBtn = CreateHeaderIconButton("\u2699", "设置"); // ⚙
        settingsBtn.Click += OnSettingsClick;
        headerRightPanel.Children.Add(settingsBtn);

        headerDock.Children.Add(headerRightPanel);
        headerBorder.Child = headerDock;
        Grid.SetRow(headerBorder, 0);
        rootGrid.Children.Add(headerBorder);

        // ── Row 1: Step Indicator ──
        var stepBorder = new Border
        {
            Background = LightBgBrush,
            BorderBrush = BorderBrush2,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 12, 0, 12)
        };

        var stepPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Step 1: Circle + Label
        var step1Group = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        _circle1 = CreateStepCircle("1");
        step1Group.Children.Add(_circle1);
        _label1 = new TextBlock
        {
            Text = "数据准备",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = PrimaryBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        step1Group.Children.Add(_label1);
        stepPanel.Children.Add(step1Group);

        // Line 1
        _line1 = new Border
        {
            Width = 60,
            Height = 2,
            Background = LineDefaultBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 12, 0)
        };
        stepPanel.Children.Add(_line1);

        // Step 2: Circle + Label
        var step2Group = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        _circle2 = CreateStepCircle("2");
        step2Group.Children.Add(_circle2);
        _label2 = new TextBlock
        {
            Text = "翻译配置",
            FontSize = 14,
            Foreground = DisabledLabelBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        step2Group.Children.Add(_label2);
        stepPanel.Children.Add(step2Group);

        // Line 2
        _line2 = new Border
        {
            Width = 60,
            Height = 2,
            Background = LineDefaultBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 12, 0)
        };
        stepPanel.Children.Add(_line2);

        // Step 3: Circle + Label
        var step3Group = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        _circle3 = CreateStepCircle("3");
        step3Group.Children.Add(_circle3);
        _label3 = new TextBlock
        {
            Text = "导出",
            FontSize = 14,
            Foreground = DisabledLabelBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        step3Group.Children.Add(_label3);
        stepPanel.Children.Add(step3Group);

        stepBorder.Child = stepPanel;
        Grid.SetRow(stepBorder, 1);
        rootGrid.Children.Add(stepBorder);

        // ── Row 2: Content Area ──
        _contentBorder = new Border
        {
            Background = LightBgBrush,
            Padding = new Thickness(24),
            Child = new Grid()
        };
        Grid.SetRow(_contentBorder, 2);
        rootGrid.Children.Add(_contentBorder);

        // ── Row 3: Bottom Navigation ──
        var bottomBorder = new Border
        {
            Background = WhiteBrush,
            BorderBrush = BorderBrush2,
            BorderThickness = new Thickness(0, 1, 0, 0)
        };
        var bottomPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Nav step circles
        _navCircle1 = CreateNavCircle("1");
        _navCircle1.Margin = new Thickness(0, 0, 6, 0);
        bottomPanel.Children.Add(_navCircle1);

        _navCircle2 = CreateNavCircle("2");
        _navCircle2.Margin = new Thickness(6, 0, 6, 0);
        bottomPanel.Children.Add(_navCircle2);

        _navCircle3 = CreateNavCircle("3");
        _navCircle3.Margin = new Thickness(6, 0, 20, 0);
        bottomPanel.Children.Add(_navCircle3);

        // Separator
        var separator = new Border
        {
            Width = 1,
            Height = 24,
            Background = BorderBrush2,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 20, 0)
        };
        bottomPanel.Children.Add(separator);

        // Prev button (outline style)
        _prevBtn = new Button
        {
            Content = "\u2190 上一步", // ←
            Padding = new Thickness(16, 6, 16, 6),
            Margin = new Thickness(0, 0, 12, 0),
            FontSize = 14,
            FontFamily = AppFontFamily,
            Cursor = Cursors.Hand,
            Background = Brushes.Transparent,
            Foreground = PrimaryBrush,
            BorderBrush = PrimaryBrush,
            BorderThickness = new Thickness(1)
        };
        _prevBtn.Click += (s, e) => _vm.GoPrevCommand.Execute(null);
        bottomPanel.Children.Add(_prevBtn);

        // Next button (primary style)
        _nextBtn = new Button
        {
            Content = "下一步 \u2192", // →
            Padding = new Thickness(16, 6, 16, 6),
            FontSize = 14,
            FontFamily = AppFontFamily,
            FontWeight = FontWeights.SemiBold,
            Cursor = Cursors.Hand,
            Background = PrimaryBrush,
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0)
        };
        _nextBtn.Click += (s, e) => _vm.GoNextCommand.Execute(null);
        bottomPanel.Children.Add(_nextBtn);

        bottomBorder.Child = bottomPanel;
        Grid.SetRow(bottomBorder, 3);
        rootGrid.Children.Add(bottomBorder);

        Content = rootGrid;

        // Subscribe to ViewModel changes
        _vm.PropertyChanged += OnViewModelPropertyChanged;

        // Initial state
        UpdateStepIndicator(_vm.CurrentStep);
        UpdateContentPanel(_vm.CurrentStep);
        UpdateNavigationButtons(_vm.CurrentStep);
    }

    private Button CreateHeaderIconButton(string icon, string tooltip)
    {
        var btn = new Button
        {
            Content = new TextBlock
            {
                Text = icon,
                FontSize = 18,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            },
            Width = 36,
            Height = 36,
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            ToolTip = tooltip,
            FontFamily = AppFontFamily,
            Margin = new Thickness(2, 0, 2, 0)
        };

        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Button.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateHeaderButtonTemplate()));
        btn.Style = style;

        return btn;
    }

    private ControlTemplate CreateHeaderButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));

        var factory = new FrameworkElementFactory(typeof(Border));
        factory.Name = "rootBorder";
        factory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
        factory.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        factory.SetValue(Border.WidthProperty, 36.0);
        factory.SetValue(Border.HeightProperty, 36.0);

        var contentPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        factory.AppendChild(contentPresenter);

        template.VisualTree = factory;

        // Hover trigger
        var hoverTrigger = new Trigger
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty,
            new SolidColorBrush(Color.FromRgb(229, 229, 229)), "rootBorder"));
        template.Triggers.Add(hoverTrigger);

        return template;
    }

    private static Border CreateStepCircle(string number)
    {
        var border = new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(16),
            Background = DisabledCircleBrush,
            Child = new TextBlock
            {
                Text = number,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        return border;
    }

    private static Border CreateNavCircle(string number)
    {
        var border = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(14),
            Background = DisabledCircleBrush,
            Child = new TextBlock
            {
                Text = number,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        return border;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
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
        // Step 1 circle
        _circle1.Background = step == 1 ? PrimaryBrush
            : step > 1 ? GreenBrush
            : DisabledCircleBrush;
        _label1.Foreground = step == 1 ? PrimaryBrush
            : step > 1 ? GreenBrush
            : DisabledLabelBrush;
        _label1.FontWeight = step == 1 ? FontWeights.Bold : FontWeights.Normal;

        // Step 2 circle
        _circle2.Background = step == 2 ? PrimaryBrush
            : step > 2 ? GreenBrush
            : DisabledCircleBrush;
        _label2.Foreground = step == 2 ? PrimaryBrush
            : step > 2 ? GreenBrush
            : DisabledLabelBrush;
        _label2.FontWeight = step == 2 ? FontWeights.Bold : FontWeights.Normal;

        // Step 3 circle
        _circle3.Background = step == 3 ? PrimaryBrush
            : DisabledCircleBrush;
        _label3.Foreground = step == 3 ? PrimaryBrush
            : DisabledLabelBrush;
        _label3.FontWeight = step == 3 ? FontWeights.Bold : FontWeights.Normal;

        // Lines
        _line1.Background = step >= 2 ? GreenBrush : LineDefaultBrush;
        _line2.Background = step >= 3 ? GreenBrush : LineDefaultBrush;

        // Nav circles
        _navCircle1.Background = step == 1 ? PrimaryBrush
            : step > 1 ? GreenBrush
            : DisabledCircleBrush;
        _navCircle2.Background = step == 2 ? PrimaryBrush
            : step > 2 ? GreenBrush
            : DisabledCircleBrush;
        _navCircle3.Background = step == 3 ? PrimaryBrush
            : DisabledCircleBrush;
    }

    private void UpdateContentPanel(int step)
    {
        var contentGrid = (Grid)_contentBorder.Child;
        contentGrid.Children.Clear();

        switch (step)
        {
            case 1:
                _step1Panel ??= new Step1Panel(_vm.Step1VM);
                contentGrid.Children.Add(_step1Panel);
                break;
            case 2:
                _step2Panel ??= new Step2Panel(_vm.Step2VM);
                contentGrid.Children.Add(_step2Panel);
                break;
            case 3:
                _step3Panel ??= new Step3Panel(_vm.Step3VM);
                contentGrid.Children.Add(_step3Panel);
                break;
        }
    }

    private void UpdateNavigationButtons(int step)
    {
        // Prev button
        _prevBtn.IsEnabled = step > 1;
        _prevBtn.Opacity = step > 1 ? 1.0 : 0.4;

        // Next button
        if (step == 3)
        {
            _nextBtn.Content = "完成 \u2713"; // ✓
            _nextBtn.Background = GreenBrush;
            _nextBtn.Foreground = Brushes.White;
            _nextBtn.IsEnabled = true;
            _nextBtn.Opacity = 1.0;
        }
        else
        {
            _nextBtn.Content = "下一步 \u2192"; // →
            _nextBtn.Background = PrimaryBrush;
            _nextBtn.Foreground = Brushes.White;
            _nextBtn.IsEnabled = true;
            _nextBtn.Opacity = 1.0;
        }
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsDialog(_vm.SettingsVM)
        {
            Owner = this
        };
        dialog.ShowDialog();
    }

    protected override void OnClosed(EventArgs e)
    {
        _vm.PropertyChanged -= OnViewModelPropertyChanged;
        base.OnClosed(e);
    }
}
