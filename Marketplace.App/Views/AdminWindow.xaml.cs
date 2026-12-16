using System.Windows;
using System.Windows.Controls;
using Marketplace.App.Models;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class AdminWindow : Window
{
    private readonly ApiService _api;
    private List<CategoryModel> _categories = new();

    public AdminWindow(ApiService api)
    {
        InitializeComponent();
        _api = api;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync(int? productId = null, int? categoryId = null, int? pointId = null)
    {
        _categories = await _api.GetCategoriesAsync();
        CategoriesList.ItemsSource = _categories;
        ProductCategoryCombo.ItemsSource = _categories;
        CategoriesList.SelectedItem = _categories.FirstOrDefault(c => c.Id == categoryId);

        var products = await _api.GetProductsAsync(null, null, null, null);
        ProductsGrid.ItemsSource = products;
        ProductsGrid.SelectedItem = products.FirstOrDefault(p => p.Id == productId);

        var points = await _api.GetPickupPointsAsync();
        PointsList.ItemsSource = points;
        PointsList.SelectedItem = points.FirstOrDefault(p => p.Id == pointId);
    }

    private void Product_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is not ProductModel p) return;
        NameBox.Text = p.Name;
        PriceBox.Text = p.Price.ToString("0.##");
        DescriptionBox.Text = p.Description;
        ProductCategoryCombo.SelectedItem = _categories.FirstOrDefault(c => c.Id == p.CategoryId);
        ImageBox.Text = p.ImagePath;
        PackBox.Text = p.PackQuantity?.ToString();
        StockBox.Text = p.StockQuantity.ToString();
        AvailableCheck.IsChecked = p.IsAvailable;
    }

    private void NewProduct_Click(object sender, RoutedEventArgs e) => ClearProductForm();

    private void ClearProductForm()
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

        string? error = null;
        if (string.IsNullOrWhiteSpace(NameBox.Text)) error = "Укажите название товара";
        else if (price is null or <= 0) error = "Цена должна быть положительным числом";
        else if (ProductCategoryCombo.SelectedItem is not CategoryModel) error = "Выберите категорию";
        else if (stock is null or < 0) error = "Количество на складе должно быть целым неотрицательным числом";
        else if (PackBox.Text.Trim() != "" && pack is null or <= 0) error = "Количество в упаковке должно быть целым положительным числом или пустым";
        if (error != null)
        {
            Ui.Error(error);
            return;
        }

        var request = new
        {
            name = NameBox.Text.Trim(),
            price,
            description = DescriptionBox.Text.Trim(),
            categoryId = ((CategoryModel)ProductCategoryCombo.SelectedItem).Id,
            imagePath = ImageBox.Text.Trim(),
            packQuantity = PackBox.Text.Trim() == "" ? null : pack,
            stockQuantity = stock,
            isAvailable = AvailableCheck.IsChecked == true
        };

        if (ProductsGrid.SelectedItem is ProductModel selected)
        {
            if (Ui.Done(await _api.UpdateProductAsync(selected.Id, request), $"Товар «{request.name}» сохранён"))
                await LoadAsync(productId: selected.Id);
        }
        else if (Ui.Done(await _api.CreateProductAsync(request), $"Товар «{request.name}» добавлен"))
        {
            ClearProductForm();
            await LoadAsync();
        }
    }

    private void Category_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (CategoriesList.SelectedItem is CategoryModel c) CategoryNameBox.Text = c.Name;
    }

    private async void AddCategory_Click(object sender, RoutedEventArgs e)
    {
        var name = CategoryNameBox.Text.Trim();
        if (name == "")
        {
            Ui.Error("Введите название категории");
            return;
        }
        if (!Ui.Done(await _api.CreateCategoryAsync(name), $"Категория «{name}» добавлена")) return;
        CategoryNameBox.Text = "";
        await LoadAsync();
    }

    private async void SaveCategory_Click(object sender, RoutedEventArgs e)
    {
        if (CategoriesList.SelectedItem is not CategoryModel c)
        {
            Ui.Error("Выберите категорию в списке");
            return;
        }
        var name = CategoryNameBox.Text.Trim();
        if (name == "")
        {
            Ui.Error("Введите название категории");
            return;
        }
        if (Ui.Done(await _api.UpdateCategoryAsync(c.Id, name), $"Категория переименована в «{name}»"))
            await LoadAsync(categoryId: c.Id);
    }

    private void Point_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (PointsList.SelectedItem is not PickupPointModel p) return;
        PointNameBox.Text = p.Name;
        PointAddressBox.Text = p.Address;
    }

    private bool ReadPoint(out string name, out string address)
    {
        name = PointNameBox.Text.Trim();
        address = PointAddressBox.Text.Trim();
        if (name != "" && address != "") return true;
        Ui.Error("Введите название и адрес ПВЗ");
        return false;
    }

    private async void AddPoint_Click(object sender, RoutedEventArgs e)
    {
        if (!ReadPoint(out var name, out var address)) return;
        if (!Ui.Done(await _api.CreatePickupPointAsync(name, address), $"ПВЗ «{name}» добавлен")) return;
        PointNameBox.Text = PointAddressBox.Text = "";
        await LoadAsync();
    }

    private async void SavePoint_Click(object sender, RoutedEventArgs e)
    {
        if (PointsList.SelectedItem is not PickupPointModel p)
        {
            Ui.Error("Выберите ПВЗ в списке");
            return;
        }
        if (!ReadPoint(out var name, out var address)) return;
        if (Ui.Done(await _api.UpdatePickupPointAsync(p.Id, name, address), $"ПВЗ «{name}» сохранён"))
            await LoadAsync(pointId: p.Id);
    }

    private async void DeletePoint_Click(object sender, RoutedEventArgs e)
    {
        if (PointsList.SelectedItem is not PickupPointModel p)
        {
            Ui.Error("Выберите ПВЗ в списке");
            return;
        }
        if (!Ui.Confirm($"Удалить ПВЗ «{p.Name}»?")) return;
        if (!Ui.Done(await _api.DeletePickupPointAsync(p.Id), $"ПВЗ «{p.Name}» удалён")) return;
        PointNameBox.Text = PointAddressBox.Text = "";
        await LoadAsync();
    }

    private void Orders_Click(object sender, RoutedEventArgs e) => new OrdersWindow(_api, true) { Owner = this }.ShowDialog();
}
