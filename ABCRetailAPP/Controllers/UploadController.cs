using Microsoft.AspNetCore.Mvc;
using ABCRetailAPP.Models;
using ABCRetailAPP.Services;

namespace ABCRetailAPP.Controllers
{
    public class UploadController : Controller
    {
        private readonly IFunctionsApi _api;

        public UploadController(IFunctionsApi api)
        {
            _api = api;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(FileUploadModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    if (model.ProofOfPayment != null && model.ProofOfPayment.Length > 0)
                    {
                        // Upload file using Functions API
                        var fileName = await _api.UploadProofOfPAymentAsync(model.ProofOfPayment, null, null);

                        // If your API supports file share or contracts upload, add here
                        // await _api.UploadToFileShareAsync(model.ProofOfPayment, "contracts", "payments"); 

                        TempData["Success"] = $"File uploaded successfully! File name: {fileName}";

                        return View(new FileUploadModel());
                    }
                    else
                    {
                        ModelState.AddModelError("ProofOfPayment", "Please select a valid file to upload.");
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error uploading file: {ex.Message}");
                }
            }
            return View(model);
        }
    }
}
