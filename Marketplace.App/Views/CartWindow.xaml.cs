using System.Windows;
using Marketplace.App.Models;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class CartWindow : Window
{
    private readonly ApiService _api;
    private CartResponse _cart = new();

    public CartWindow(ApiService api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _cart = await _api.GetCartAsync();
        CartGrid.ItemsSource = _cart.Items;
        TotalText.Text = $"Итого: {_cart.TotalSum:N2} ₽";
    }

    private async Task ChangeQuantityAsync(int delta)
    {
        if (CartGrid.SelectedItem is not CartItemModel item) return;
        if (Ui.Ok(await _api.UpdateCartItemAsync(item.Id, item.Quantity + delta))) await LoadAsync();
    }

    private async void Increase_Click(object sender, RoutedEventArgs e) => await ChangeQuantityAsync(1);
    private async void Decrease_Click(object sender, RoutedEventArgs e) => await ChangeQuantityAsync(-1);

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (CartGrid.SelectedItem is not CartItemModel item) return;
        if (Ui.Ok(await _api.RemoveCartItemAsync(item.Id))) await LoadAsync();
    }

    private async void Checkout_Click(object sender, RoutedEventArgs e)
    {
        if (_cart.Items.Count == 0)
        {
            MessageBox.Show("Корзина пуста");
            return;
        }

        var lines = _cart.Items.Select(i => new OrderLine(i.ClothingId, i.Quantity));
        if (new CheckoutWindow(_api, lines, _cart.TotalSum, true) { Owner = this }.ShowDialog() == true)
            await LoadAsync();
    }
}
