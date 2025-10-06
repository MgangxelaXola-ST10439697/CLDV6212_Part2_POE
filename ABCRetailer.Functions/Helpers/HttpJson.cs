using System.IO;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker.Http;

namespace ABCRetailers.Helpers
{
    public static class HttpJson
    {
        // Deserialize request body into a typed object
        {
            static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults)

            public static async Task<T?> ReadAsync<T>(HttpRequestData req)
        {
            using var s = req.Body;
            return await JsonSerializer.DeserializeAsync<T>(s, _json);
        }

        public static HttpResponseData Ok<T>(HttpRequestData req, T body)
            => Write(req, HttpStatusCode.OK, body);

        public static HttpResponseData Created<T>(HttpRequestData req, T body)
            => Write(req, HttpStatusCode.Created, body);

        public static HttpResponseData Bad(HttpRequestData req, string message)
            => Text(req, HttpStatusCode.BadRequest, message);

        public static HttpResponseData NoContent(HttpRequestData req)
        {
            var r = req.CreateResponse(HttpStatusCode.NoContent);
            return r;
        }

        public static HttpResponseData Text(HttpRequestData req, HttpStatusCode code, string message)
        {
            var r = req.CreateResponse(code);
            r.Headers.Add("Content-Type", "text/plain; charset=utf-8");
            r.WriteString(message, Encoding.UTF8);
            return r;
        }

        private static HttpResponseData Write<T>(HttpRequestData req, HttpStatusCode code)
        {
            var r = req.CreateResponse(code);
            r.Headers.Add("Content-Type", "application/json; charset=utf-8");
            var json = JsonSerializer.Serialize(body, _json);
            r.WriteString(json, Encoding.UTF8);
            return r;
        }
}