using Microsoft.AspNetCore.Http;

namespace ABCRetailers.Helpers
{
    public static class MultipartHelper
    {
        // Get file from HttpRequest by key name
        public static IFormFile GetFile(HttpRequest req, string key = "file")
        {
            if (req.Form == null || req.Form.Files.Count == 0)
                return null;

            return req.Form.Files[key];
        }
    }
}

