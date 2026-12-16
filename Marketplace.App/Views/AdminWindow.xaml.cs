using System.Windows;
using System.Windows.Controls;
using Marketplace.App.Models;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class AdminWindow : Window
{
    private readonly ApiService _api;

    public AdminWindow(ApiService api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var categories = await _api.GetCategoriesAsync();
        CategoriesList.ItemsSource = categories;
        ProductCategoryCombo.ItemsSource = categories;
        ProductsGrid.ItemsSource = await _api.GetProductsAsync(null, null, null, null);
        PointsList.ItemsSource = await _api.GetPickupPointsAsync();
    }

    private void Product_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is not ProductModel p) return;
        NameBox.Text = p.Name;
        PriceBox.Text = p.Price.ToString("0.##");
        DescriptionBox.Text = p.Description;
        ProductCategoryCombo.SelectedItem = ((List<CategoryModel>)ProductCategoryCombo.ItemsSource).FirstOrDefault(c => c.Id == p.CategoryId);
        ImageBox.Text = p.ImagePath;
        PackBox.Text = p.PackQuantity?.ToString();
        StockBox.Text = p.StockQuantity.ToString();
        AvailableCheck.IsChecked = p.IsAvailable;
    }

    private void NewProduct_Click(object sender, RoutedEventArgs e)
    {
        ProductsGrid.SelectedItem = null;
        NameBox.Text = PriceBox.Text = DescriptionBox.Text = ImageBox.Text = PackBox.Text = StockBox.Text = "";
        ProductCategoryCombo.SelectedItem = null;
        AvailableCheck.IsChecked = true;
    }

    private async void SaveProduct_Click(object sender, RoutedEventArgs e)
    {
        var price = Ui.ParseDecimal(PriceBox.Text);
        var stock = Ui.ParseInt(StockBox.Text);
        var pack = Ui.ParseInt(PackBox.Text);
        if (price == null || stock == null || (PackBox.Text.Trim() != "" && pack == null))
        {
            MessageBox.Show("Проверьте цену и количество");
            return;
        }
        if (ProductCategoryCombo.SelectedItem is not CategoryModel category)
        {
            MessageBox.Show("Выберите категорию");
            return;
        }

        var request = new
        {
            name = NameBox.Text,
            price,
            description = DescriptionBox.Text,
            categoryId = category.Id,
            imagePath = ImageBox.Text,
            packQuantity = pack,
            stockQuantity = stock,
            isAvailable = AvailableCheck.IsChecked == true
        };

        var error = ProductsGrid.SelectedItem is ProductModel selected
            ? await _api.UpdateProductAsync(selected.Id, request)
            : await _api.CreateProductAsync(request);
        if (Ui.Ok(error)) await LoadAsync();
    }

    private void Category_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (CategoriesList.SelectedItem is CategoryModel c) CategoryNameBox.Text = c.Name;
    }

    private async void AddCategory_Click(object sender, RoutedEventArgs e)
    {
        if (Ui.Ok(await _api.CreateCategoryAsync(CategoryNameBox.Text))) await LoadAsync();
    }

    private async void SaveCategory_Click(object sender, RoutedEventArgs e)
    {
        if (CategoriesList.SelectedItem is not CategoryModel c) return;
        if (Ui.Ok(await _api.UpdateCategoryAsync(c.Id, CategoryNameBox.Text))) await LoadAsync();
    }

    private void Point_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (PointsList.SelectedItem is not PickupPointModel p) return;
        PointNameBox.Text = p.Name;
        PointAddressBox.Text = p.Address;
    }

    private async void AddPoint_Click(object sender, RoutedEventArgs e)
    {
        if (Ui.Ok(await _api.CreatePickupPointAsync(PointNameBox.Text, PointAddressBox.Text))) await LoadAsync();
    }

    private async void SavePoint_Click(object sender, RoutedEventArgs e)
    {
        if (PointsList.SelectedItem is not PickupPointModel p) return;
        if (Ui.Ok(await _api.UpdatePickupPointAsync(p.Id, PointNameBox.Text, PointAddressBox.Text))) await LoadAsync();
    }

    private async void DeletePoint_Click(object sender, RoutedEventArgs e)
    {
        if (PointsList.SelectedItem is not PickupPointModel p) return;
        if (Ui.Ok(await _api.DeletePickupPointAsync(p.Id))) await LoadAsync();
    }

    private void Orders_Click(object sender, RoutedEventArgs e) => new OrdersWindow(_api, true) { Owner = this }.ShowDialog();
}
