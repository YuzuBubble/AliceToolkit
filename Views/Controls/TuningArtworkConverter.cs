using System.Globalization;
using System.Windows.Data;
using AliceToolkit.Models;
using AliceToolkit.Services;

namespace AliceToolkit.Views.Controls;

public sealed class TuningArtworkConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        GachaPull pull => GameMediaCatalog.TuningIcon(pull.ItemId, pull.DisplayName),
        GachaSighting sighting => GameMediaCatalog.Icon(sighting.ItemName),
        string name => GameMediaCatalog.Icon(name),
        _ => null
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
