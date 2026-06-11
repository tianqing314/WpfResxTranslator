using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace WpfResxTranslator.Converters;

/// <summary>0-100 的进度值映射为像素宽度。ConverterParameter 为最大宽度（默认 396）。</summary>
public class ProgressToWidthConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var max = 396.0;
        if (parameter is string s && double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v))
            max = v;
        return value is double d ? d / 100.0 * max : 0.0;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>取消状态映射为标题文字。</summary>
public class CancelledToTitleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? "⏸\uFE0F 翻译已取消" : "✅ 翻译完成！";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>取消状态映射为标题颜色（橙/绿）。</summary>
public class CancelledToTitleColorConverter : IValueConverter
{
    private static readonly SolidColorBrush Orange = new(Color.FromRgb(0xFF, 0x98, 0x00));
    private static readonly SolidColorBrush Green = new(Color.FromRgb(0x4C, 0xAF, 0x50));
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Orange : Green;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>整数 &gt; 0 显示控件，否则折叠。</summary>
public class IntGreaterThanZeroToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is int i && i > 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>布尔反转后映射 Visibility（true→Collapsed）。</summary>
public class InvertBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>布尔映射 Visibility（true→Visible）。</summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>布尔反转。</summary>
public class InvertBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b ? !b : value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b ? !b : value;
}

/// <summary>测试连接按钮文字。输入可为 bool 或 ConnectionStatus 字符串（“已连接”）。</summary>
public class BoolToTestBtnContentConverter : IValueConverter
{
    private static bool IsConnected(object v)
        => v is true || (v is string s && s == "已连接");
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => IsConnected(value) ? "\u2705 已连接" : "测试连接";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>测试连接按钮背景色。</summary>
public class BoolToTestBtnBgConverter : IValueConverter
{
    private static readonly SolidColorBrush ConnectedBg = new(Color.FromRgb(0xE8, 0xF5, 0xE9));
    private static readonly SolidColorBrush DefaultBg = new(Color.FromRgb(0xF0, 0xF0, 0xF0));
    private static bool IsConnected(object v)
        => v is true || (v is string s && s == "已连接");
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => IsConnected(value) ? ConnectedBg : DefaultBg;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>测试连接按钮前景色。</summary>
public class BoolToTestBtnFgConverter : IValueConverter
{
    private static readonly SolidColorBrush ConnectedFg = new(Color.FromRgb(0x2E, 0x7D, 0x32));
    private static readonly SolidColorBrush DefaultFg = new(Color.FromRgb(0x33, 0x33, 0x33));
    private static bool IsConnected(object v)
        => v is true || (v is string s && s == "已连接");
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => IsConnected(value) ? ConnectedFg : DefaultFg;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>DataGridRow 转换为行号（从 1 开始）。</summary>
public class RowToIndexConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is System.Windows.Controls.DataGridRow row ? row.GetIndex() + 1 : 0;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>布尔双向反转转换器（用于 RadioButton 互斥绑定）。ConverterParameter="invert" 时反转布尔值。</summary>
public class BoolToBoolConverter : IValueConverter
{
    private static bool IsInvert(object parameter)
        => parameter is string s && string.Equals(s, "invert", StringComparison.OrdinalIgnoreCase);

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b)
            return IsInvert(parameter) ? !b : b;
        return false;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b)
            return IsInvert(parameter) ? !b : b;
        return false;
    }
}

/// <summary>非空非空字符串映射为 Visible，否则 Collapsed。</summary>
public class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is string s && !string.IsNullOrEmpty(s) ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>模型显示项与字符串值的双向转换。</summary>
public class ModelDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is WpfResxTranslator.Views.ModelDisplayItem item)
            return item.Value;
        return value;
    }
}
