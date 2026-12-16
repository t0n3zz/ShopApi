using System.Windows;
using System.Windows.Media.Imaging;
using Marketplace.App.Models;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class ProductWindow : Window
{
    private readonly ApiService _api;
    private readonly int _productId;

    public ProductWindow(ApiService api, int productId)
    {
        InitializeComponent();
        _api = api;
        _productId = productId;
        ReviewPanel.Visibility = _api.IsAuthenticated ? Visibility.Visible : Visibility.Collapsed;
        DeleteReviewButton.Visibility = _api.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var product = await _api.GetProductAsync(_productId);
        if (product == null) return;

        Title = product.Name;
        NameText.Text = product.Name;
        CategoryText.Text = "Категория: " + product.CategoryName;
        PriceText.Text = $"Цена: {product.Price:N2} ₽";
        StockText.Text = product.StockText;
        PackText.Text = product.PackText;
        RatingText.Text = $"Средняя оценка: {product.AverageRating:F1} / 5";
        DescriptionText.Text = product.Description;
        ProductImage.Source = LoadImage(product.ImageUrl);

        ReviewsGrid.ItemsSource = (await _api.GetReviewsAsync(_productId)).Reviews;
    }

    private BitmapImage LoadImage(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) uri = new Uri(ProductModel.NoPhotoUrl);
        var image = new BitmapImage(uri);
        image.DownloadFailed += (_, _) => ProductImage.Source = new BitmapImage(new Uri(ProductModel.NoPhotoUrl));
        return image;
    }

    private async void AddReview_Click(object sender, RoutedEventArgs e)
    {
        if (!Ui.Done(await _api.AddReviewAsync(_productId, RatingCombo.SelectedIndex + 1, ReviewBox.Text.Trim()), "Отзыв добавлен")) return;
        ReviewBox.Text = "";
        await LoadAsync();
    }

    private async void DeleteReview_Click(object sender, RoutedEventArgs e)
    {
        if (ReviewsGrid.SelectedItem is not ReviewModel review)
        {
            Ui.Error("Выберите отзыв в списке");
            return;
        }
        if (!Ui.Confirm($"Удалить отзыв пользователя {review.UserName}?")) return;
        if (Ui.Done(await _api.DeleteReviewAsync(review.Id), "Отзыв удалён")) await LoadAsync();
    }
}
