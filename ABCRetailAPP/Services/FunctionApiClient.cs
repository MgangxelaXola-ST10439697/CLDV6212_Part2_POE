using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using ABCRetailAPP.Models;

namespace ABCRetailAPP.Services
{
    public class FunctionsApiClient : IFunctionsApi
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

        private const string CustomersRoute = "customers";
        private const string ProductsRoute = "products";
        private const string OrdersRoute = "orders";
        private const string UploadsRoute = "uploads/proof-of-payment";

        public FunctionsApiClient(IHttpClientFactory factory)
        {
            _http = factory.CreateClient("Functions");
        }

        // -----------------------------
        // JSON helper
        // -----------------------------
        private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage resp)
        {
            resp.EnsureSuccessStatusCode();
            var stream = await resp.Content.ReadAsStreamAsync();
            return await JsonSerializer.DeserializeAsync<T>(stream, _json)
                   ?? throw new InvalidOperationException("Failed to deserialize JSON response.");
        }

        // -----------------------------
        // CUSTOMERS
        // -----------------------------
        public async Task<List<Customer>> GetCustomersAsync()
            => await ReadJsonAsync<List<Customer>>(await _http.GetAsync(CustomersRoute));

        public async Task<Customer?> GetCustomerAsync(string id)
        {
            var resp = await _http.GetAsync($"{CustomersRoute}/{id}");
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            return await ReadJsonAsync<Customer>(resp);
        }

        public async Task<Customer> CreateCustomerAsync(Customer customer)
        {
            var resp = await _http.PostAsJsonAsync(CustomersRoute, customer, _json);
            return await ReadJsonAsync<Customer>(resp);
        }

        public async Task<Customer> UpdateCustomerAsync(string id, Customer customer)
        {
            var resp = await _http.PutAsJsonAsync($"{CustomersRoute}/{id}", customer, _json);
            return await ReadJsonAsync<Customer>(resp);
        }

        public async Task DeleteCustomerAsync(string id)
        {
            var resp = await _http.DeleteAsync($"{CustomersRoute}/{id}");
            resp.EnsureSuccessStatusCode();
        }

        // -----------------------------
        // PRODUCTS
        // -----------------------------
        public async Task<List<Product>> GetProductAsync()
            => await ReadJsonAsync<List<Product>>(await _http.GetAsync(ProductsRoute));

        public async Task<Product?> GetProductAsync(string id)
        {
            var resp = await _http.GetAsync($"{ProductsRoute}/{id}");
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            return await ReadJsonAsync<Product>(resp);
        }

        public async Task<Product> CreateProductAsync(Product product, IFormFile? imageFile)
        {
            using var form = new MultipartFormDataContent();

            form.Add(new StringContent(product.ProductName), "ProductName");
            form.Add(new StringContent(product.Description ?? string.Empty), "Description");
            form.Add(new StringContent(product.Price.ToString(System.Globalization.CultureInfo.InvariantCulture)), "Price");
            form.Add(new StringContent(product.StockAvailable.ToString()), "StockAvailable");

            if (imageFile is not null && imageFile.Length > 0)
            {
                using var stream = new StreamContent(imageFile.OpenReadStream());
                stream.Headers.ContentType = new MediaTypeHeaderValue(imageFile.ContentType);
                form.Add(stream, "file", imageFile.FileName);
            }

            var resp = await _http.PostAsync(ProductsRoute, form);
            return await ReadJsonAsync<Product>(resp);
        }

        public async Task<Product> UpdateProductAsync(Product product, string id, IFormFile? imageFile)
        {
            using var form = new MultipartFormDataContent();

            form.Add(new StringContent(product.ProductName), "ProductName");
            form.Add(new StringContent(product.Description ?? string.Empty), "Description");
            form.Add(new StringContent(product.Price.ToString(System.Globalization.CultureInfo.InvariantCulture)), "Price");
            form.Add(new StringContent(product.StockAvailable.ToString()), "StockAvailable");

            if (imageFile is not null && imageFile.Length > 0)
            {
                using var stream = new StreamContent(imageFile.OpenReadStream());
                stream.Headers.ContentType = new MediaTypeHeaderValue(imageFile.ContentType);
                form.Add(stream, "file", imageFile.FileName);
            }

            var resp = await _http.PutAsync($"{ProductsRoute}/{id}", form);
            return await ReadJsonAsync<Product>(resp);
        }

        public async Task DeleteProductAsync(string id)
        {
            var resp = await _http.DeleteAsync($"{ProductsRoute}/{id}");
            resp.EnsureSuccessStatusCode();
        }

        // -----------------------------
        // ORDERS
        // -----------------------------
        public async Task<List<Order>> GetOrdersAsync()
        {
            var resp = await _http.GetAsync(OrdersRoute);
            return await ReadJsonAsync<List<Order>>(resp);
        }

        public async Task<Order?> GetOrdersAsync(string orderId)
        {
            var resp = await _http.GetAsync($"{OrdersRoute}/{orderId}");
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            return await ReadJsonAsync<Order>(resp);
        }

        public async Task<Order> CreateOrderAsync(string customerId, string productId, int quantity)
        {
            var body = new
            {
                CustomerId = customerId,
                ProductId = productId,
                Quantity = quantity
            };

            var resp = await _http.PostAsJsonAsync(OrdersRoute, body, _json);
            return await ReadJsonAsync<Order>(resp);
        }

        public async Task UpdateOrderStatusAsync(string id, string newStatus)
        {
            var content = JsonContent.Create(new { Status = newStatus });
            var resp = await _http.PutAsync($"{OrdersRoute}/{id}/status", content);
            resp.EnsureSuccessStatusCode();
        }

        public async Task DeleteOrderStatusAsync(string id)
        {
            var resp = await _http.DeleteAsync($"{OrdersRoute}/{id}");
            resp.EnsureSuccessStatusCode();
        }

        // -----------------------------
        // FILE UPLOAD
        // -----------------------------
        public async Task<string> UploadProofOfPAymentAsync(IFormFile file, string? orderId, string? customerId)
        {
            using var form = new MultipartFormDataContent();
            using var stream = new StreamContent(file.OpenReadStream());
            stream.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);

            form.Add(stream, "file", file.FileName);
            if (!string.IsNullOrEmpty(orderId))
                form.Add(new StringContent(orderId), "orderId");
            if (!string.IsNullOrEmpty(customerId))
                form.Add(new StringContent(customerId), "customerId");

            var resp = await _http.PostAsync(UploadsRoute, form);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadAsStringAsync();
        }
    }
}
