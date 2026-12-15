using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace InternHub.Desktop.Views;

public partial class OpportunitiesView : UserControl
{
    public OpportunitiesView() => InitializeComponent();
}

/// <summary>Available width → number of card columns (ConverterParameter = minimum card width).</summary>
public sealed class OppColumnsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var min = double.TryParse(parameter?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var m) ? m : 320;
        var w = value is double d ? d : 0;
        return Math.Max(1, (int)((w + 16) / (min + 16)));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Visible only when every bound value is true.</summary>
public sealed class OppAllVisible : IMultiValueConverter
{
    public static readonly OppAllVisible Instance = new();

    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values.All(v => v is true) ? Visibility.Visible : Visibility.Collapsed;

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
