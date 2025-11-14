using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ABCRetailer.Functions.Entities;
using ABCRetailer.Functions.Helpers;
using ABCRetailer.Functions.Models;
using ABCRetailers.Functions.Helpers;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;

namespace ABCRetailers.Functions.Functions
{
    public record CustomerCreateUpdate
    {
        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
    }
    public class CustomerFunctions
    {
        private readonly string _conn;
        private readonly string _table;

        public CustomerFunctions(IConfiguration cfg)
        {
            _conn = cfg["STORAGE_CONNECTION"]
                ?? throw new InvalidOperationException("Storage connection string not configured");
            _table = cfg["TABLE_CUSTOMER"] ?? "Customer";
        }

        // -------------------------------
        // List all customers
        // -------------------------------
        [Function("Customer_List")]
        public async Task<HttpResponseData> List(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "customers")] HttpRequestData req)
        {
            var table = new TableClient(_conn, _table);
            await table.CreateIfNotExistsAsync();

            var items = new List<CustomerDto>();
            await foreach (var e in table.QueryAsync<CustomerEntity>(x => x.PartitionKey == "Customer"))
            {
                items.Add(Map.ToDto(e));
            }

            return HttpJson.Ok(req, items);
        }

        // -------------------------------
        // Get a specific customer
        // -------------------------------
        [Function("Customer_Get")]
        public async Task<HttpResponseData> Get(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "customers/{id}")] HttpRequestData req,
            string id)
        {
            var table = new TableClient(_conn, _table);
            try
            {
                var e = await table.GetEntityAsync<CustomerEntity>("Customer", id);
                return HttpJson.Ok(req, Map.ToDto(e.Value));
            }
            catch
            {
                return HttpJson.NotFound(req, "Customer not found");
            }
        }

        // -------------------------------
        // Create or update a customer
        // -------------------------------
        [Function("Customer_CreateOrUpdate")]
        public async Task<HttpResponseData> Create(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "customers")] HttpRequestData req)
        {
            var input = await HttpJson.ReadAsync<CustomerCreateUpdate>(req);

            if (input is null || string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Email))
                return HttpJson.Bad(req, "Name and Email are required");

            var table = new TableClient(_conn, _table);
            await table.CreateIfNotExistsAsync();

            var e = new CustomerEntity
            {
                Name = input.Name,
                Surname = input.Surname ?? string.Empty,
                Username = input.Username ?? string.Empty,
                Email = input.Email,
                ShippingAddress = input.ShippingAddress ?? string.Empty
            };

            await table.AddEntityAsync(e);

            return HttpJson.Created(req, Map.ToDto(e));
        }

        // -------------------------------
        // Delete a customer
        // -------------------------------
        [Function("Customer_Delete")]
        public async Task<HttpResponseData> Delete(
            [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "customers/{id}")] HttpRequestData req,
            string id)
        {
            var table = new TableClient(_conn, _table);
            await table.DeleteEntityAsync("Customer", id);
            return HttpJson.NoContent(req);
        }
    }
}