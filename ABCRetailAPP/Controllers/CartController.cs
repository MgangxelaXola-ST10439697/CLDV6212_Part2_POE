using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ABCRetailAPP.Data;
using ABCRetailAPP.Models;
using ABCRetailAPP.Models.ViewModels;
using ABCRetailAPP.Services;

namespace ABCRetailAPP.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly AuthDbContext _context;
        private readonly IFunctionsApi _api;
        private readonly ILogger<CartController> _logger;

        public CartController(AuthDbContext context, IFunctionsApi api, ILogger<CartController> logger)
        {
            _context = context;
            _api = api;
            _logger = logger;
        }

        // GET: Cart
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            if (userId == 0)
            {
                return RedirectToAction("Login", "Login");
            }

            var cartItems = await _context.Carts
                .Where(c => c.UserId == userId)
                .ToListAsync();

            var viewModel = new CartSummaryViewModel();

            foreach (var item in cartItems)
            {
                // Get current product info from Azure
                var product = await _api.GetProductAsync(item.ProductId);

                viewModel.CartItems.Add(new CartItemViewModel
                {
                    CartId = item.CartId,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.TotalPrice,
                    ImageUrl = item.ImageUrl,
                    StockAvailable = product?.StockAvailable ?? 0
                });
            }

            return View(viewModel);
        }

        // POST: Cart/AddToCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(string productId, int quantity = 1)
        {
            var userId = GetCurrentUserId();
            if (userId == 0)
            {
                TempData["Error"] = "Please log in to add items to cart.";
                return RedirectToAction("Login", "Login");
            }

            try
            {
                // Get product details from Azure
                var product = await _api.GetProductAsync(productId);
                if (product == null)
                {
                    TempData["Error"] = "Product not found.";
                    return RedirectToAction("Index", "Product");
                }

                // Check stock
                if (product.StockAvailable < quantity)
                {
                    TempData["Error"] = $"Insufficient stock. Only {product.StockAvailable} available.";
                    return RedirectToAction("Index", "Product");
                }

                // Check if item already in cart
                var existingItem = await _context.Carts
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

                if (existingItem != null)
                {
                    // Update quantity
                    existingItem.Quantity += quantity;
                    _context.Carts.Update(existingItem);
                }
                else
                {
                    // Add new item
                    var cartItem = new Cart
                    {
                        UserId = userId,
                        ProductId = productId,
                        ProductName = product.ProductName,
                        Quantity = quantity,
                        UnitPrice = product.Price,
                        ImageUrl = product.ImageUrl,
                        DateAdded = DateTime.Now
                    };
                    _context.Carts.Add(cartItem);
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = $"{product.ProductName} added to cart!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding to cart");
                TempData["Error"] = "Error adding item to cart.";
                return RedirectToAction("Index", "Product");
            }
        }

        // POST: Cart/UpdateQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int cartId, int quantity)
        {
            var userId = GetCurrentUserId();
            var cartItem = await _context.Carts
                .FirstOrDefaultAsync(c => c.CartId == cartId && c.UserId == userId);

            if (cartItem == null)
            {
                return NotFound();
            }

            if (quantity <= 0)
            {
                _context.Carts.Remove(cartItem);
            }
            else
            {
                // Check stock
                var product = await _api.GetProductAsync(cartItem.ProductId);
                if (product != null && product.StockAvailable < quantity)
                {
                    TempData["Error"] = $"Cannot update. Only {product.StockAvailable} available.";
                    return RedirectToAction("Index");
                }

                cartItem.Quantity = quantity;
                _context.Carts.Update(cartItem);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Cart updated successfully.";
            return RedirectToAction("Index");
        }

        // POST: Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartId)
        {
            var userId = GetCurrentUserId();
            var cartItem = await _context.Carts
                .FirstOrDefaultAsync(c => c.CartId == cartId && c.UserId == userId);

            if (cartItem != null)
            {
                _context.Carts.Remove(cartItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Item removed from cart.";
            }

            return RedirectToAction("Index");
        }

        // POST: Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            var userId = GetCurrentUserId();
            var cartItems = await _context.Carts
                .Where(c => c.UserId == userId)
                .ToListAsync();

            _context.Carts.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cart cleared successfully.";
            return RedirectToAction("Index");
        }

        // GET: Cart/Checkout
        public async Task<IActionResult> Checkout()
        {
            var userId = GetCurrentUserId();
            var cartItems = await _context.Carts
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index");
            }

            var viewModel = new CartSummaryViewModel();
            foreach (var item in cartItems)
            {
                viewModel.CartItems.Add(new CartItemViewModel
                {
                    CartId = item.CartId,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    TotalPrice = item.TotalPrice,
                    ImageUrl = item.ImageUrl
                });
            }

            return View(viewModel);
        }

        // POST: Cart/ConfirmCheckout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmCheckout()
        {
            var userId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return RedirectToAction("Login", "Login");
            }

            var cartItems = await _context.Carts
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index");
            }

            try
            {
                // Create orders for each cart item
                foreach (var item in cartItems)
                {
                    // Get customer ID from Azure Table (assuming username matches)
                    var customers = await _api.GetCustomersAsync();
                    var customer = customers.FirstOrDefault(c => c.Username == user.Username);

                    if (customer != null)
                    {
                        await _api.CreateOrderAsync(customer.RowKey, item.ProductId, item.Quantity);
                    }
                }

                // Clear cart after successful order creation
                _context.Carts.RemoveRange(cartItems);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Orders placed successfully!";
                return RedirectToAction("Confirmation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing checkout");
                TempData["Error"] = "Error processing your order. Please try again.";
                return RedirectToAction("Index");
            }
        }

        // GET: Cart/Confirmation
        public IActionResult Confirmation()
        {
            return View();
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            return userIdClaim != null ? int.Parse(userIdClaim.Value) : 0;
        }
    }
}