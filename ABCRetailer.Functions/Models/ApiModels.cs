using System;

namespace ABCRetailers.Models
{
    // -------------------------------
    // Customer DTO
    // -------------------------------
    public class CustomerDto
    {
        public string Id { get; set; }      // Assigned by system
        public string Name { get; set; }
        public string Email { get; set; }
    }

    // -------------------------------
    // Product DTO
    // -------------------------------
    public class ProductDto
    {
        public string Id { get; set; }      // Assigned by system
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
    }

    // -------------------------------
    // Order DTO
    // -------------------------------
    public class OrderDto
    {
        public string Id { get; set; }        // Assigned by system
        public string CustomerId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }    // Pending / Processed
        public decimal TotalAmount { get; set; }
    }
}
