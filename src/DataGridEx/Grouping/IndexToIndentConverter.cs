using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DataGridEx;

/// <summary>Отступ плашки группировки по её индексу (лесенка уровней).</summary>
public sealed class IndexToIndentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        int index = value is int i ? i : 0;
        return new Thickness(index * 16, 0, 0, 2);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}