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

    private async void MoveToCart_Click(object sender, RoutedEventArgs e)
    {
        if (FavoritesGrid.SelectedItem is not FavoriteModel item) return;
        if (!Ui.Ok(await _api.AddToCartAsync(item.ClothingId, 1))) return;
        await _api.RemoveFavoriteAsync(item.ClothingId);
        await LoadAsync();
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (FavoritesGrid.SelectedItem is not FavoriteModel item) return;
        if (Ui.Ok(await _api.RemoveFavoriteAsync(item.ClothingId))) await LoadAsync();
    }
}
