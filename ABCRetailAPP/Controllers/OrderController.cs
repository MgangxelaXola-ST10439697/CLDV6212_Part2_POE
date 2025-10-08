using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ABCRetailAPP.Models;
using ABCRetailAPP.Models.ViewModels;
using ABCRetailAPP.Services;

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
        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(model);
            return View(model);
        }

        var customer = await _api.GetCustomerAsync(model.CustomerId);
        var product = await _api.GetProductAsync(model.ProductId);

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
}
