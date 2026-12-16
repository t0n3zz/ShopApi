using Marketplace.App.Models;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Marketplace.App.Services;

public class ApiService
{
    public const string BaseUrl = "http://localhost:5179";

    private readonly HttpClient _http = new() { BaseAddress = new Uri(BaseUrl) };

    public string Login { get; private set; } = "";
    public string Role { get; private set; } = "";
    public bool IsAuthenticated => Login != "";
    public bool IsAdmin => Role == "Admin";

    private record LoginResponse(string Access_token, string Login, string Role);

    public async Task<string?> LoginAsync(string login, string password)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/auth/login", new { login, password });
            if (!response.IsSuccessStatusCode) return await ErrorText(response);

            var result = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Access_token);
            Login = result.Login;
            Role = result.Role;
            return null;
        }
        catch (HttpRequestException)
        {
            return "Сервер недоступен";
        }
    }

    public Task<string?> RegisterAsync(string login, string password, string confirmPassword) =>
        Send(HttpMethod.Post, "api/auth/register", new { login, password, confirmPassword });

    public void Logout()
    {
        _http.DefaultRequestHeaders.Authorization = null;
        Login = "";
        Role = "";
    }

    public Task<List<ProductModel>> GetProductsAsync(string? search, int? categoryId, decimal? minPrice, decimal? maxPrice)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) query.Add("search=" + Uri.EscapeDataString(search));
        if (categoryId.HasValue) query.Add("categoryId=" + categoryId);
        if (minPrice.HasValue) query.Add("minPrice=" + minPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (maxPrice.HasValue) query.Add("maxPrice=" + maxPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return GetList<ProductModel>("api/clothing?" + string.Join("&", query));
    }

    public async Task<ProductModel?> GetProductAsync(int id) => await Get<ProductModel>($"api/clothing/{id}");
    public Task<string?> CreateProductAsync(object product) => Send(HttpMethod.Post, "api/clothing", product);
    public Task<string?> UpdateProductAsync(int id, object product) => Send(HttpMethod.Put, $"api/clothing/{id}", product);

    public Task<List<CategoryModel>> GetCategoriesAsync() => GetList<CategoryModel>("api/categories");
    public Task<string?> CreateCategoryAsync(string name) => Send(HttpMethod.Post, "api/categories", new { name });
    public Task<string?> UpdateCategoryAsync(int id, string name) => Send(HttpMethod.Put, $"api/categories/{id}", new { name });

    public Task<List<PickupPointModel>> GetPickupPointsAsync() => GetList<PickupPointModel>("api/pickup-points");
    public Task<string?> CreatePickupPointAsync(string name, string address) => Send(HttpMethod.Post, "api/pickup-points", new { name, address });
    public Task<string?> UpdatePickupPointAsync(int id, string name, string address) => Send(HttpMethod.Put, $"api/pickup-points/{id}", new { name, address });
    public Task<string?> DeletePickupPointAsync(int id) => Send(HttpMethod.Delete, $"api/pickup-points/{id}");

    public async Task<CartResponse> GetCartAsync() => await Get<CartResponse>("api/cart") ?? new CartResponse();
    public Task<string?> AddToCartAsync(int clothingId, int quantity) => Send(HttpMethod.Post, "api/cart", new { clothingId, quantity });
    public Task<string?> UpdateCartItemAsync(int cartItemId, int quantity) => Send(HttpMethod.Patch, $"api/cart/{cartItemId}", new { quantity });
    public Task<string?> RemoveCartItemAsync(int cartItemId) => Send(HttpMethod.Delete, $"api/cart/{cartItemId}");

    public Task<List<FavoriteModel>> GetFavoritesAsync() => GetList<FavoriteModel>("api/favorites");
    public Task<string?> AddFavoriteAsync(int clothingId) => Send(HttpMethod.Post, $"api/favorites/{clothingId}");
    public Task<string?> RemoveFavoriteAsync(int clothingId) => Send(HttpMethod.Delete, $"api/favorites/{clothingId}");

    public async Task<ReviewsResponse> GetReviewsAsync(int clothingId) => await Get<ReviewsResponse>($"api/reviews/{clothingId}") ?? new ReviewsResponse();
    public Task<string?> AddReviewAsync(int clothingId, int rating, string text) => Send(HttpMethod.Post, "api/reviews", new { clothingId, rating, text });
    public Task<string?> DeleteReviewAsync(int id) => Send(HttpMethod.Delete, $"api/reviews/{id}");

    public Task<string?> CreateOrderAsync(IEnumerable<OrderLine> items, string deliveryType, string? deliveryAddress, int? pickupPointId, bool fromCart) =>
        Send(HttpMethod.Post, "api/orders", new { items, deliveryType, deliveryAddress, pickupPointId, fromCart });
    public Task<List<OrderModel>> GetOrdersAsync(bool all, string sort) => GetList<OrderModel>((all ? "api/orders/all" : "api/orders") + "?sort=" + sort);
    public async Task<OrderModel?> GetOrderAsync(int id) => await Get<OrderModel>($"api/orders/{id}");
    public Task<List<string>> GetStatusesAsync() => GetList<string>("api/orders/statuses");
    public Task<string?> UpdateOrderStatusAsync(int id, string status) => Send(HttpMethod.Patch, $"api/orders/{id}/status", new { status });

    public event Action? SessionExpired;

    private void CheckSession(HttpResponseMessage response)
    {
        if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized || !IsAuthenticated) return;
        Logout();
        SessionExpired?.Invoke();
    }

    private async Task<T?> Get<T>(string url)
    {
        try
        {
            var response = await _http.GetAsync(url);
            CheckSession(response);
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<T>() : default;
        }
        catch (HttpRequestException) { return default; }
    }

    private async Task<List<T>> GetList<T>(string url) => await Get<List<T>>(url) ?? new List<T>();

    private async Task<string?> Send(HttpMethod method, string url, object? body = null)
    {
        try
        {
            var request = new HttpRequestMessage(method, url);
            if (body != null) request.Content = JsonContent.Create(body);
            var response = await _http.SendAsync(request);
            CheckSession(response);
            return response.IsSuccessStatusCode ? null : await ErrorText(response);
        }
        catch (HttpRequestException)
        {
            return "Сервер недоступен";
        }
    }

    private static async Task<string> ErrorText(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrWhiteSpace(text) && !text.TrimStart().StartsWith('{')) return text;
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest) return "Проверьте правильность заполнения полей";
        return response.StatusCode switch
        {
            System.Net.HttpStatusCode.Unauthorized => "Требуется вход в аккаунт",
            System.Net.HttpStatusCode.Forbidden => "Недостаточно прав",
            System.Net.HttpStatusCode.NotFound => "Не найдено",
            _ => "Ошибка: " + (int)response.StatusCode
        };
    }
}
