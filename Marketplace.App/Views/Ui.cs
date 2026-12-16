using System.Globalization;
using System.Windows;

namespace Marketplace.App.Views;

public static class Ui
{
    public static bool Ok(string? error)
    {
        if (error != null) MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
        return error == null;
    }

    public static decimal? ParseDecimal(string text) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;

    public static int? ParseInt(string text) => int.TryParse(text.Trim(), out var value) ? value : null;
}
