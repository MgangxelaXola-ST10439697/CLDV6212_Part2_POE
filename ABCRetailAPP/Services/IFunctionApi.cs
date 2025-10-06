using ABCRetailAPP.Models;

namespace ABCRetailAPP.Services
{
    public interface IFunctionsApi
    {
        // -------------------------------
        // Customers (Table Storage)
        // -------------------------------
        Task<List<Customer>> GetCustomersAsync();
        Task<Customer?> GetCustomerAsync(string id);
        Task<Customer> CreateCustomerAsync(Customer customer);
        Task<Customer> UpdateCustomerAsync(string id, Customer customer);
        Task DeleteCustomerAsync(string id);

        // -------------------------------
        // Products (Blob Storage - e.g. product images)
        // -------------------------------
        Task<List<Product>> GetProductAsync();
        Task<Product?> GetProductAsync(string id);
        Task<Product> CreateProductAsync(Product product, IFormFile? imageFile);
        Task<Product> UpdateProductAsync(Product product, string id, IFormFile? imageFile);
        Task DeleteProductAsync(string id);

        // -------------------------------
        // Orders (Queue Storage)
        // -------------------------------
        Task<List<Order>> GetOrdersAsync();
        Task<Order?> GetOrdersAsync(string orderId);
        Task<Order> CreateOrderAsync(string customerId, string productId, int quantity);
        Task UpdateOrderStatusAsync(string id, string newStatus);
        Task DeleteOrderStatusAsync(string id);

        // -------------------------------
        // Files (File Storage)
        // -------------------------------
        Task<string> UploadProofOfPAymentAsync(IFormFile file, string? orderId, string? customerId);
    }
}
