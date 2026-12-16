using System.Windows;
using Marketplace.App.Models;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class FavoritesWindow : Window
{
    private readonly ApiService _api;

    public FavoritesWindow(ApiService api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync() => FavoritesGrid.ItemsSource = await _api.GetFavoritesAsync();

    private FavoriteModel? Selected()
    {
        if (FavoritesGrid.SelectedItem is FavoriteModel item) return item;
        Ui.Error("Выберите товар в списке");
        return null;
    }

    private async void MoveToCart_Click(object sender, RoutedEventArgs e)
    {
        if (Selected() is not { } item) return;
        if (!item.IsAvailable)
        {
            Ui.Error("Товар сейчас недоступен для покупки");
            return;
        }
        if (!Ui.Ok(await _api.AddToCartAsync(item.ClothingId, 1))) return;

        await _api.RemoveFavoriteAsync(item.ClothingId);
        await LoadAsync();
        MessageBox.Show($"«{item.Name}» перенесён в корзину", "Готово");
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (Selected() is not { } item) return;
        if (Ui.Done(await _api.RemoveFavoriteAsync(item.ClothingId), $"«{item.Name}» удалён из избранного"))
            await LoadAsync();
    }
}
