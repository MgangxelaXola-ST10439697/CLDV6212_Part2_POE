using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Azure;
using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;


namespace ABCRetailers.Functions.Functions
{
    public class CustomerFunctions
    {
        private readonly string _conn;
        private readonly string _table;

        public CustomerFunctions(IConfiguration cfg)
        {
            _conn = cfg["STORAGE_CONNECTION"] ?? throw new InvalidOperationException("Storage connection string not configured");
            _table = cfg["TABLE_CUSTOMER"] ?? "Customer";
        }

        // ? List all customers
        [Function("Customer_List")]
        public async Task<HttpResponseData> List(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "customers")] HttpRequestData req)
        {
            var table = new TableClient(_conn, _table);
            await table.CreateIfNotExistsAsync();

            var customers = new List<CustomerDto>();
            await foreach (var entity in table.QueryAsync<CustomerEntity>(x => x.PartitionKey == "Customer"))
            {
                customers.Add(Map.ToDto(entity));
            }

            return HttpJson.Ok(req, customers);
        }

        // ? Get a specific customer
        [Function("Customer_Get")]
        public async Task<HttpResponseData> Get(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "customers/{id}")] HttpRequestData req,
            string id)
        {
            var table = new TableClient(_conn, _table);

            try
            {
                var entity = await table.GetEntityAsync<CustomerEntity>("Customer", id);
                return HttpJson.Ok(req, Map.ToDto(entity.Value));
            }
            catch
            {
                return HttpJson.NotFound(req, "Customer not found");
            }
        }

        // ? Create or update a customer
        [Function("Customer_CreateOrUpdate")]
        public async Task<HttpResponseData> CreateOrUpdate(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", "put", Route = "customers")] HttpRequestData req)
        {
            var table = new TableClient(_conn, _table);
            await table.CreateIfNotExistsAsync();

            var body = await HttpJson.ReadBodyAsync<CustomerDto>(req);

            if (string.IsNullOrWhiteSpace(body.CustomerId))
                body.CustomerId = Guid.NewGuid().ToString();

            var entity = Map.ToEntity(body);
            await table.UpsertEntityAsync(entity);

            return HttpJson.Ok(req, $"Customer '{body.FullName}' added or updated successfully");
        }

        // ? Delete customer
        [Function("Customer_Delete")]
        public async Task<HttpResponseData> Delete(
            [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "customers/{id}")] HttpRequestData req,
            string id)
        {
            var table = new TableClient(_conn, _table);
            try
            {
                await table.DeleteEntityAsync("Customer", id);
                return HttpJson.Ok(req, $"Customer '{id}' deleted successfully");
            }
            catch
            {
                return HttpJson.NotFound(req, "Customer not found");
            }
        }
    }
}
