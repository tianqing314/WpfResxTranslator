using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfResxTranslator.Views;

public partial class AboutDialog : Window
{
    private static readonly (string Key, string Desc)[] Shortcuts =
    {
        ("Ctrl+Z",      "撤销编辑"),
        ("Ctrl+Y",      "重做编辑"),
        ("↑↓←→",        "单元格间导航"),
        ("Enter",       "下一行 / 确认编辑"),
        ("Shift+Click", "选择连续多行")
    };

    private static readonly string[] Steps =
    {
        "数据准备：点击「扫描项目」自动识别 .resx 中的中文文本，或「导入 Excel」加载已有翻译文件。",
        "添加语言列：在表格上方点击「＋添加列」，从下拉框选择目标语言，自动添加 Comment 列和翻译列。",
        "翻译配置：进入 Step 2，选择目标语言和翻译模型，配置 API Key 后点击「开始翻译」。",
        "编辑校对：支持双击单元格直接编辑翻译内容，Ctrl+Z 撤销、Ctrl+Y 重做。",
        "导出结果：进入 Step 3，可导出为 Excel 文件或按语言拆分为独立 .resx 文件。"
    };

    public AboutDialog()
    {
        InitializeComponent();
        BuildSteps();
        BuildShortcutTable();
    }

    private void BuildSteps()
    {
        for (int i = 0; i < Steps.Length; i++)
        {
            var sp = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 8),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            sp.Children.Add(new TextBlock
            {
                Text = $"{i + 1}.",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)FindResource("PrimaryBrush"),
                Margin = new Thickness(4, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Top
            });
            sp.Children.Add(new TextBlock
            {
                Text = Steps[i],
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Foreground = (Brush)FindResource("TextSecondaryBrush"),
                LineHeight = 22
            });
            StepsPanel.Children.Add(sp);
        }
    }

    private void BuildShortcutTable()
    {
        var borderBrush = (Brush)FindResource("BorderBrush");
        var keyBg = (Brush)FindResource("LighterBgBrush");

        for (int i = 0; i < Shortcuts.Length; i++)
        {
            ShortcutGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var keyBorder = new Border
            {
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 1, i < Shortcuts.Length - 1 ? 1 : 0),
                Padding = new Thickness(10, 6, 10, 6),
                Background = keyBg,
                Child = new TextBlock
                {
                    Text = Shortcuts[i].Key,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = (Brush)FindResource("TextPrimaryBrush")
                }
            };
            Grid.SetRow(keyBorder, i);
            Grid.SetColumn(keyBorder, 0);
            ShortcutGrid.Children.Add(keyBorder);

            var descBorder = new Border
            {
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 0, i < Shortcuts.Length - 1 ? 1 : 0),
                Padding = new Thickness(10, 6, 10, 6),
                Child = new TextBlock
                {
                    Text = Shortcuts[i].Desc,
                    FontSize = 13,
                    Foreground = (Brush)FindResource("TextSecondaryBrush")
                }
            };
            Grid.SetRow(descBorder, i);
            Grid.SetColumn(descBorder, 1);
            ShortcutGrid.Children.Add(descBorder);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
