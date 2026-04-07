using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AiDebate.Converters;

/// <summary>IsLoading=false일 때 텍스트 표시용 (로딩 완료 후 본문 노출)</summary>
[ValueConversion(typeof(bool), typeof(Visibility))]
public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
