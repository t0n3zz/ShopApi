using System.Windows;
using System.Windows.Controls;
using Marketplace.App.Models;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class OrdersWindow : Window
{
    private readonly ApiService _api;
    private readonly bool _allOrders;

    public OrdersWindow(ApiService api, bool allOrders)
    {
        InitializeComponent();
        _api = api;
        _allOrders = allOrders;
        Title = allOrders ? "Все заказы" : "Мои заказы";
        UserColumn.Visibility = allOrders ? Visibility.Visible : Visibility.Collapsed;
        StatusPanel.Visibility = allOrders ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) =>
        {
            if (_allOrders) StatusCombo.ItemsSource = await _api.GetStatusesAsync();
            await LoadAsync();
        };
    }

    private async Task LoadAsync()
    {
        var sort = SortCombo.SelectedIndex == 1 ? "asc" : "desc";
        OrdersGrid.ItemsSource = await _api.GetOrdersAsync(_allOrders, sort);
        ItemsGrid.ItemsSource = null;
    }

    private async void Sort_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) await LoadAsync();
    }

    private void Order_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderModel order) return;
        ItemsGrid.ItemsSource = order.Items;
        StatusCombo.SelectedItem = order.Status;
    }

    private async void SaveStatus_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderModel order || StatusCombo.SelectedItem is not string status) return;
        if (Ui.Ok(await _api.UpdateOrderStatusAsync(order.Id, status))) await LoadAsync();
    }
}
