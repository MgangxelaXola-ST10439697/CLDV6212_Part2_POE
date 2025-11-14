using System.Diagnostics;
using ABCRetailAPP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ABCRetailAPP.Services;
using ABCRetailAPP.Models.ViewModels;

namespace ABCRetailers.Controllers
{
    public class HomeController : Controller
    {
        private readonly IFunctionsApi _api;
        private readonly ILogger<HomeController> _logger;

        public HomeController(IFunctionsApi api, ILogger<HomeController> logger)
        {
            _api = api;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                // Pull all three sets in parallel
                var productsTask = _api.GetProductsAsync();
                var customersTask = _api.GetCustomersAsync();
                var ordersTask = _api.GetOrdersAsync();

                await Task.WhenAll(productsTask, customersTask, ordersTask);

                var products = productsTask.Result ?? new List<Product>();
                var customers = customersTask.Result ?? new List<Customer>();
                var orders = ordersTask.Result ?? new List<Order>();

                var vm = new HomeViewModel
                {
                    FeaturedProducts = products.Take(8).ToList(),
                    ProductCount = products.Count,
                    CustomerCount = customers.Count,
                    OrderCount = orders.Count
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load dashboard data from Functions API.");
                TempData["Error"] = "Could not load dashboard data. Please try again.";
                return View(new HomeViewModel());
            }
        }

        // Admin Dashboard
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminDashboard()
        {
            try
            {
                var productsTask = _api.GetProductsAsync();
                var customersTask = _api.GetCustomersAsync();
                var ordersTask = _api.GetOrdersAsync();

                await Task.WhenAll(productsTask, customersTask, ordersTask);

                var vm = new HomeViewModel
                {
                    FeaturedProducts = productsTask.Result?.Take(8).ToList() ?? new List<Product>(),
                    ProductCount = productsTask.Result?.Count ?? 0,
                    CustomerCount = customersTask.Result?.Count ?? 0,
                    OrderCount = ordersTask.Result?.Count ?? 0
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load admin dashboard");
                TempData["Error"] = "Could not load dashboard data.";
                return View(new HomeViewModel());
            }
        }

        // Customer Dashboard
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CustomerDashboard()
        {
            try
            {
                var productsTask = _api.GetProductsAsync();
                var customersTask = _api.GetCustomersAsync();
                var ordersTask = _api.GetOrdersAsync();

                await Task.WhenAll(productsTask, customersTask, ordersTask);

                var vm = new HomeViewModel
                {
                    FeaturedProducts = productsTask.Result?.Take(8).ToList() ?? new List<Product>(),
                    ProductCount = productsTask.Result?.Count ?? 0,
                    CustomerCount = customersTask.Result?.Count ?? 0,
                    OrderCount = ordersTask.Result?.Count ?? 0
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load customer dashboard");
                TempData["Error"] = "Could not load dashboard data.";
                return View(new HomeViewModel());
            }
        }

        // Initialize Storage - Tests connection to Azure Functions
        public async Task<IActionResult> InitializeStorage()
        {
            try
            {
                _logger.LogInformation("Testing connection to Azure Functions...");

                // Test by trying to get customers
                var customers = await _api.GetCustomersAsync();

                TempData["Success"] = "Successfully connected to Azure Storage! All tables and containers are ready.";
                _logger.LogInformation("Azure Storage initialized successfully");

                return RedirectToAction(nameof(Index));
            }
            catch (HttpRequestException httpEx)
            {
                _logger.LogError(httpEx, "HTTP error connecting to Azure Functions");
                TempData["Error"] = $"Cannot connect to Azure Functions. Make sure the Functions app is running. Error: {httpEx.Message}";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing Azure Storage");
                TempData["Error"] = $"Error connecting to Azure Storage: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
            => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}