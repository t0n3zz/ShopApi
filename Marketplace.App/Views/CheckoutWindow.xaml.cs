using System.Windows;
using Marketplace.App.Models;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class CheckoutWindow : Window
{
    private const decimal MinDeliverySum = 600;

    private readonly ApiService _api;
    private readonly List<OrderLine> _lines;
    private readonly bool _fromCart;

    public CheckoutWindow(ApiService api, IEnumerable<OrderLine> lines, decimal total, bool fromCart)
    {
        InitializeComponent();
        _api = api;
        _lines = lines.ToList();
        _fromCart = fromCart;

        TotalText.Text = $"Сумма заказа: {total:N2} ₽";
        DeliveryRadio.IsEnabled = total >= MinDeliverySum;
        if (!DeliveryRadio.IsEnabled)
            DeliveryHint.Text = $"Доставка доступна для заказов от {MinDeliverySum} ₽";

        Loaded += async (_, _) =>
        {
            PickupCombo.ItemsSource = await _api.GetPickupPointsAsync();
            PickupCombo.SelectedIndex = 0;
        };
    }

    private void Delivery_Changed(object sender, RoutedEventArgs e)
    {
        if (AddressBox == null) return;
        AddressBox.IsEnabled = DeliveryRadio.IsChecked == true;
        PickupCombo.IsEnabled = PickupRadio.IsChecked == true;
    }

    private async void Confirm_Click(object sender, RoutedEventArgs e)
    {
        var delivery = DeliveryRadio.IsChecked == true;
        if (delivery && string.IsNullOrWhiteSpace(AddressBox.Text))
        {
            Ui.Error("Укажите адрес доставки");
            return;
        }
        if (!delivery && PickupCombo.SelectedItem is not PickupPointModel)
        {
            Ui.Error("Выберите ПВЗ");
            return;
        }

        ConfirmButton.IsEnabled = false;
        var error = await _api.CreateOrderAsync(_lines,
            delivery ? "Delivery" : "Pickup",
            delivery ? AddressBox.Text.Trim() : null,
            delivery ? null : ((PickupPointModel)PickupCombo.SelectedItem).Id,
            _fromCart);
        ConfirmButton.IsEnabled = true;

        if (!Ui.Done(error, "Заказ оформлен. Его можно посмотреть в разделе «Мои заказы»")) return;
        DialogResult = true;
    }
}
