using System.Windows;
using System.Windows.Controls;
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

    private async Task LoadAsync(int? selectId = null)
    {
        _cart = await _api.GetCartAsync();
        CartGrid.ItemsSource = _cart.Items;
        CartGrid.SelectedItem = _cart.Items.FirstOrDefault(i => i.Id == selectId);
        TotalText.Text = _cart.Items.Count == 0 ? "Корзина пуста" : $"Итого: {_cart.TotalSum:N2} ₽";
        CheckoutButton.IsEnabled = _cart.Items.Count > 0;
    }

    private void Cart_Selected(object sender, SelectionChangedEventArgs e)
    {
        var item = CartGrid.SelectedItem as CartItemModel;
        EditPanel.IsEnabled = item != null;
        QuantityBox.Text = item?.Quantity.ToString() ?? "";
    }

    private async Task SetQuantityAsync(int quantity)
    {
        if (CartGrid.SelectedItem is not CartItemModel item) return;
        if (quantity < 1)
        {
            Ui.Error("Количество должно быть не меньше 1. Чтобы убрать товар, нажмите «Удалить из корзины»");
            QuantityBox.Text = item.Quantity.ToString();
            return;
        }

        if (Ui.Ok(await _api.UpdateCartItemAsync(item.Id, quantity)))
            await LoadAsync(item.Id);
        else
            QuantityBox.Text = item.Quantity.ToString();
    }

    private async void Increase_Click(object sender, RoutedEventArgs e) =>
        await SetQuantityAsync(((CartItemModel)CartGrid.SelectedItem).Quantity + 1);

    private async void Decrease_Click(object sender, RoutedEventArgs e) =>
        await SetQuantityAsync(((CartItemModel)CartGrid.SelectedItem).Quantity - 1);

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        var quantity = Ui.ParseInt(QuantityBox.Text);
        if (quantity == null)
        {
            Ui.Error("Введите количество целым числом");
            return;
        }
        await SetQuantityAsync(quantity.Value);
    }

    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (CartGrid.SelectedItem is not CartItemModel item) return;
        if (!Ui.Confirm($"Удалить «{item.Name}» из корзины?")) return;
        if (Ui.Done(await _api.RemoveCartItemAsync(item.Id), "Товар удалён из корзины")) await LoadAsync();
    }

    private async void Checkout_Click(object sender, RoutedEventArgs e)
    {
        var lines = _cart.Items.Select(i => new OrderLine(i.ClothingId, i.Quantity));
        if (new CheckoutWindow(_api, lines, _cart.TotalSum, true) { Owner = this }.ShowDialog() == true)
            await LoadAsync();
    }
}
