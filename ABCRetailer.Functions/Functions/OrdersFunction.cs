using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ABCRetailer.Functions.Entities;
using ABCRetailer.Functions.Helpers;
using ABCRetailer.Functions.Models;
using ABCRetailers.Helpers;
using ABCRetailers.Models;
using Azure.Data.Tables;
using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;

namespace ABCRetailer.Functions.Functions
{
    public class OrdersFunctions
    {
        private readonly string _conn;
        private readonly string _ordersTable;
        private readonly string _productsTable;
        private readonly string _customersTable;
        private readonly string _queueOrder;
        private readonly string _queueStock;

        public OrdersFunctions(IConfiguration cfg)
        {
            _conn = cfg["STORAGE_CONNECTION"] ?? throw new InvalidOperationException("Missing STORAGE_CONNECTION");
            _ordersTable = cfg["TABLE_ORDER"] ?? "Order";
            _productsTable = cfg["TABLE_PRODUCT"] ?? "Product";
            _customersTable = cfg["TABLE_CUSTOMER"] ?? "Customer";
            _queueOrder = cfg["QUEUE_ORDER_NOTIFICATIONS"] ?? "order-notifications";
            _queueStock = cfg["QUEUE_STOCK_UPDATES"] ?? "stock-updates";
        }

        // ============================
        // GET ALL ORDERS
        // ============================
        [Function("Orders_List")]
        public async Task<HttpResponseData> List(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "orders")] HttpRequestData req)
        {
            var table = new TableClient(_conn, _ordersTable);
            await table.CreateIfNotExistsAsync();

            var items = new List<OrderDto>();
            await foreach (var e in table.QueryAsync<OrderEntity>(x => x.PartitionKey == "Order"))
            {
                items.Add(Map.ToDto(e));
            }

            return HttpJson.Ok(req, items);
        }

        // ============================
        // GET A SINGLE ORDER BY ID
        // ============================
        [Function("Orders_Get")]
        public async Task<HttpResponseData> Get(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "orders/{id}")] HttpRequestData req,
            string id)
        {
            var table = new TableClient(_conn, _ordersTable);
            try
            {
                var e = await table.GetEntityAsync<OrderEntity>("Order", id);
                return HttpJson.Ok(req, Map.ToDto(e.Value));
            }
            catch
            {
                return HttpJson.NotFound(req, "Order not found");
            }
        }

        // ============================
        // CREATE A NEW ORDER
        // ============================
        [Function("Orders_Create")]
        public async Task<HttpResponseData> Create(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "orders")] HttpRequestData req)
        {
            var body = await HttpJson.ReadAsync<Dictionary<string, object>>(req);
            if (body == null) return HttpJson.Bad(req, "Invalid JSON body");

            var customerId = body.TryGetValue("CustomerId", out var c) ? c?.ToString() ?? "" : "";
            var productId = body.TryGetValue("ProductId", out var p) ? p?.ToString() ?? "" : "";
            var quantity = body.TryGetValue("Quantity", out var q) ? Convert.ToInt32(q) : 0;
            var totalPrice = body.TryGetValue("TotalPrice", out var t) ? Convert.ToDouble(t) : 0;
            var orderDate = DateTimeOffset.Now;

            if (string.IsNullOrWhiteSpace(customerId))
                return HttpJson.Bad(req, "CustomerId is required");

            if (string.IsNullOrWhiteSpace(productId))
                return HttpJson.Bad(req, "ProductId is required");

            var entity = new OrderEntity
            {
                PartitionKey = "Order",
                RowKey = Guid.NewGuid().ToString(),
                CustomerId = customerId,
                ProductId = productId,
                Quantity = quantity,
                TotalPrice = totalPrice,
                OrderDate = orderDate
            };

            var table = new TableClient(_conn, _ordersTable);
            await table.CreateIfNotExistsAsync();
            await table.AddEntityAsync(entity);

            // Send message to order notifications queue
            var queueClient = new QueueClient(_conn, _queueOrder);
            await queueClient.CreateIfNotExistsAsync();
            var message = $"New order placed: {entity.RowKey} for Customer {entity.CustomerId}";
            await queueClient.SendMessageAsync(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(message)));

            return HttpJson.Created(req, Map.ToDto(entity));
        }

        // ============================
        // UPDATE ORDER
        // ============================
        [Function("Orders_Update")]
        public async Task<HttpResponseData> Update(
            [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "orders/{id}")] HttpRequestData req,
            string id)
        {
            var table = new TableClient(_conn, _ordersTable);
            try
            {
                var resp = await table.GetEntityAsync<OrderEntity>("Order", id);
                var entity = resp.Value;

                var body = await HttpJson.ReadAsync<Dictionary<string, object>>(req);
                if (body == null) return HttpJson.Bad(req, "Invalid JSON body");

                if (body.TryGetValue("Quantity", out var q))
                    entity.Quantity = Convert.ToInt32(q);

                if (body.TryGetValue("TotalPrice", out var t))
                    entity.TotalPrice = Convert.ToDouble(t);

                await table.UpdateEntityAsync(entity, entity.ETag, TableUpdateMode.Replace);

                // Send message to stock updates queue
                var queueClient = new QueueClient(_conn, _queueStock);
                await queueClient.CreateIfNotExistsAsync();
                var message = $"Order updated: {entity.RowKey}, new quantity = {entity.Quantity}";
                await queueClient.SendMessageAsync(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(message)));

                return HttpJson.Ok(req, Map.ToDto(entity));
            }
            catch
            {
                return HttpJson.NotFound(req, "Order not found");
            }
        }

        // ============================
        // DELETE ORDER
        // ============================
        [Function("Orders_Delete")]
        public async Task<HttpResponseData> Delete(
            [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "orders/{id}")] HttpRequestData req,
            string id)
        {
            var table = new TableClient(_conn, _ordersTable);
            try
            {
                await table.DeleteEntityAsync("Order", id);
                return HttpJson.Ok(req, $"Order {id} deleted successfully");
            }
            catch
            {
                return HttpJson.NotFound(req, "Order not found");
            }
        }
    }
}
