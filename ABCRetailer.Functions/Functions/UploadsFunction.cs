using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ABCRetailers.Helpers;
using Azure.Storage.Blobs;
using Azure.Storage.Files.Shares;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;

namespace ABCRetailers.Functions.Functions
{
    public class UploadsFunctions
    {
        private readonly string _conn;
        private readonly string _proofs;
        private readonly string _share;
        private readonly string _shareDir;

        public UploadsFunctions(IConfiguration cfg)
        {
            _conn = cfg["STORAGE_CONNECTION"] ?? throw new InvalidOperationException("Missing STORAGE_CONNECTION setting");
            _proofs = cfg["BLOB_PAYMENT_PROOFS"] ?? "payment-proofs";
            _share = cfg["FILESHARE_CONTRACTS"] ?? "contract";
            _shareDir = cfg["FILESHARE_DIR_PAYMENTS"] ?? "payments";
        }

        [Function("Uploads_ProofOfPayment")]
        public async Task<HttpResponseData> Proof(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "uploads/proof-of-payment")] HttpRequestData req)
        {
            var contentType = req.Headers.TryGetValues("Content-Type", out var ct)
                ? ct.FirstOrDefault()
                : "application/json";

            if (!contentType.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
                return req.CreateResponse(System.Net.HttpStatusCode.BadRequest);

            // Assume you have a MultipartHelper implemented elsewhere
            var form = await MultipartHelper.ParseAsync(req.Body, contentType);
            var file = form.Files.FirstOrDefault(f => f.FieldName == "ProofOfPayment");
            if (file is null || file.Data.Length == 0)
                return req.CreateResponse(System.Net.HttpStatusCode.BadRequest);

            var orderId = form.Text.GetValueOrDefault("OrderId");
            var customerName = form.Text.GetValueOrDefault("CustomerName");

            // Upload to Blob Storage
            var container = new BlobContainerClient(_conn, _proofs);
            await container.CreateIfNotExistsAsync();
            var blobName = $"{Guid.NewGuid():N}-{file.FileName}";
            var blob = container.GetBlobClient(blobName);

            await using (var s = file.Data)
            {
                await blob.UploadAsync(s);
            }

            // Upload metadata to Azure File Share
            var share = new ShareClient(_conn, _share);
            await share.CreateIfNotExistsAsync();
            var root = share.GetRootDirectoryClient();
            var dir = root.GetSubdirectoryClient(_shareDir);
            await dir.CreateIfNotExistsAsync();

            var fileClient = dir.GetFileClient(blobName + ".txt");
            var meta = $"UploadedAtUtc: {DateTimeOffset.Now:O}\nOrderId: {orderId}";
            var bytes = System.Text.Encoding.UTF8.GetBytes(meta);
            using var ms = new MemoryStream(bytes);
            await fileClient.CreateAsync(ms.Length);
            await fileClient.UploadAsync(ms);

            var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await response.WriteAsJsonAsync(new
            {
                fileName = blobName,
                blobUrl = blob.Uri.ToString()
            });

            return response;
        }
    }
}
