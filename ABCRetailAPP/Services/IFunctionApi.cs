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
        // Products (Blob Storage)
        // -------------------------------
        Task<List<Product>> GetProductsAsync(); // ✅ FIXED: plural "Products"
        Task<Product?> GetProductAsync(string id);
        Task<Product> CreateProductAsync(Product product, IFormFile? imageFile);
        Task<Product> UpdateProductAsync(Product product, string id, IFormFile? imageFile);
        Task DeleteProductAsync(string id);

        // -------------------------------
        // Orders (Queue/Table Storage)
        // -------------------------------
        Task<List<Order>> GetOrdersAsync();
        Task<Order?> GetOrderAsync(string orderId); // ✅ FIXED: singular "Order"
        Task<Order> CreateOrderAsync(string customerId, string productId, int quantity);
        Task UpdateOrderStatusAsync(string id, string newStatus);
        Task DeleteOrderAsync(string id); // ✅ FIXED: renamed from DeleteOrderStatusAsync

        // -------------------------------
        // Files (File Storage)
        // -------------------------------
        Task<string> UploadProofOfPaymentAsync(IFormFile file, string? orderId, string? customerName);
    }
}
