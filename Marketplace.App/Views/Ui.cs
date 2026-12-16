using System.Globalization;
using System.Windows;

namespace Marketplace.App.Views;

public static class Ui
{
    public static bool Ok(string? error)
    {
        if (error != null) Error(error);
        return error == null;
    }

    public static bool Done(string? error, string success)
    {
        if (error != null)
        {
            Error(error);
            return false;
        }
        MessageBox.Show(success, "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        return true;
    }

    public static void Error(string message) =>
        MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);

    public static bool Confirm(string question) =>
        MessageBox.Show(question, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public static decimal? ParseDecimal(string text) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;

    public static int? ParseInt(string text) => int.TryParse(text.Trim(), out var value) ? value : null;
}
