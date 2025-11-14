using System.Linq;
using System.Threading.Tasks;
using ABCRetailAPP.Models;
using ABCRetailAPP.Models.ViewModels;
using ABCRetailAPP.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ABCRetailAPP.Controllers;

public class OrderController : Controller
{
    private readonly IFunctionsApi _api;
    private readonly ILogger<OrderController> _logger;

    public OrderController(IFunctionsApi api, ILogger<OrderController> logger)
    {
        _api = api;
        _logger = logger;
    }

    // -------------------------------
    // LIST
    // -------------------------------
    public async Task<IActionResult> Index()
    {
        var orders = await _api.GetOrdersAsync();
        return View(orders.OrderByDescending(o => o.OrderDate).ToList());
    }

    // -------------------------------
    // CREATE
    // -------------------------------
    public async Task<IActionResult> Create()
    {
        var vm = new OrderCreateViewModel
        {
            Customers = await _api.GetCustomersAsync(),
            Products = await _api.GetProductsAsync()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderCreateViewModel model)
    {
        
        _logger.LogInformation("=== ORDER CREATE DEBUG ===");
        _logger.LogInformation($"CustomerId: '{model.CustomerId ?? "NULL"}'");
        _logger.LogInformation($"ProductId: '{model.ProductId ?? "NULL"}'");
        _logger.LogInformation($"Quantity: {model.Quantity}");
        _logger.LogInformation($"OrderDate: {model.OrderDate}");
        _logger.LogInformation($"ModelState.IsValid: {ModelState.IsValid}");

        
        if (!ModelState.IsValid)
        {
            foreach (var error in ModelState)
            {
                _logger.LogError($"Key: {error.Key}, Errors: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(model);
            return View(model);
        }

        _logger.LogInformation("Attempting to fetch customer and product...");

        var customer = await _api.GetCustomerAsync(model.CustomerId);
        var product = await _api.GetProductAsync(model.ProductId);

        _logger.LogInformation($"Customer found: {customer != null}");
        _logger.LogInformation($"Product found: {product != null}");

        if (customer != null)
        {
            _logger.LogInformation($"Customer: {customer.Name} {customer.Surname}");
        }

        if (product != null)
        {
            _logger.LogInformation($"Product: {product.ProductName}, Price: {product.Price}");
        }

        if (customer is null || product is null)
        {
            ModelState.AddModelError("", "Invalid customer or product selected.");
            await PopulateDropdowns(model);
            return View(model);
        }

        if (product.StockAvailable < model.Quantity)
        {
            ModelState.AddModelError("Quantity", $"Insufficient stock. Available: {product.StockAvailable}");
            await PopulateDropdowns(model);
            return View(model);
        }

        var saved = await _api.CreateOrderAsync(model.CustomerId, model.ProductId, model.Quantity);
        TempData["Success"] = "Order created successfully!";
        return RedirectToAction(nameof(Index));
    }

    // -------------------------------
    // DETAILS
    // -------------------------------
    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();
        var order = await _api.GetOrderAsync(id);
        return order is null ? NotFound() : View(order);
    }

    // -------------------------------
    // EDIT
    // -------------------------------
    public async Task<IActionResult> Edit(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();
        var order = await _api.GetOrderAsync(id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Order posted)
    {
        if (!ModelState.IsValid) return View(posted);

        await _api.UpdateOrderStatusAsync(posted.OrderId, posted.Status);
        TempData["Success"] = "Order updated successfully!";
        return RedirectToAction(nameof(Index));
    }

    // -------------------------------
    // DELETE
    // -------------------------------
    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        await _api.DeleteOrderAsync(id);
        TempData["Success"] = "Order deleted successfully!";
        return RedirectToAction(nameof(Index));
    }

    // -------------------------------
    // Helpers
    // -------------------------------
    private async Task PopulateDropdowns(OrderCreateViewModel model)
    {
        model.Customers = await _api.GetCustomersAsync();
        model.Products = await _api.GetProductsAsync();
    }

    // GET: Order/MyOrders (For Customers)
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> MyOrders()
    {
        try
        {
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Index", "Login");
            }

            var allOrders = await _api.GetOrdersAsync();
            var myOrders = allOrders.Where(o => o.Username == username)
                                     .OrderByDescending(o => o.OrderDate)
                                     .ToList();

            return View(myOrders);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading customer orders");
            TempData["Error"] = "Error loading your orders.";
            return View(new List<Order>());
        }
    }

    // GET: Order/Manage (For Admins)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Manage()
    {
        try
        {
            var orders = await _api.GetOrdersAsync();
            return View(orders.OrderByDescending(o => o.OrderDate).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading orders for management");
            TempData["Error"] = "Error loading orders.";
            return View(new List<Order>());
        }
    }

    // POST: Order/UpdateStatus (For Admins)
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(string orderId, string status)
    {
        try
        {
            await _api.UpdateOrderStatusAsync(orderId, status);
            TempData["Success"] = $"Order status updated to {status}";
            return RedirectToAction(nameof(Manage));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order status");
            TempData["Error"] = "Error updating order status.";
            return RedirectToAction(nameof(Manage));
        }
    }
}
