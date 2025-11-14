using System.ComponentModel.DataAnnotations;

namespace ABCRetailAPP.Models.ViewModels
{
    public class CartItemViewModel
    {
        public int CartId { get; set; }
        public string ProductId { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string? ImageUrl { get; set; }
        public int StockAvailable { get; set; }
    }

    public class CartSummaryViewModel
    {
        public List<CartItemViewModel> CartItems { get; set; } = new List<CartItemViewModel>();
        public decimal SubTotal => CartItems.Sum(item => item.TotalPrice);
        public decimal Tax => SubTotal * 0.15m; // 15% VAT
        public decimal GrandTotal => SubTotal + Tax;
        public int TotalItems => CartItems.Sum(item => item.Quantity);
    }
}