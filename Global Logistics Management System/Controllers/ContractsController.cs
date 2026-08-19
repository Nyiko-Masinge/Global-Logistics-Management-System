using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace Global_Logistics_Management_System.Controllers
{
    [Authorize]
    // MVC controller for contract screens (list, details, create/edit/delete).
    // Delegating data persistence to the Web API via GlmsApiClient.
    public class ContractsController : Controller
    {
        private readonly GlmsApiClient _apiClient;
        private readonly FileService _fileService;

        public ContractsController(GlmsApiClient apiClient, FileService fileService)
        {
            _apiClient = apiClient;
            _fileService = fileService;
        }

        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate, string status)
        {
            try
            {
                var contracts = await _apiClient.GetContractsAsync(startDate, endDate, status);
                return View(contracts);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error loading contracts: {ex.Message}");
                return View(Enumerable.Empty<Contract>());
            }
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var contract = await _apiClient.GetContractByIdAsync(id.Value);
            if (contract == null) return NotFound();

            return View(contract);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var clients = await _apiClient.GetClientsAsync();
            ViewData["Clients"] = new SelectList(clients, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Contract contract, IFormFile pdfUpload)
        {
            ModelState.Remove("Client");
            ModelState.Remove("ServiceRequests");
            ModelState.Remove("PdfPath");

            if (pdfUpload != null)
            {
                try
                {
                    contract.PdfPath = await _fileService.UploadContractPdfAsync(pdfUpload);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("PdfPath", ex.Message);
                }
            }

            if (ModelState.IsValid)
            {
                var created = await _apiClient.CreateContractAsync(contract);
                if (created != null)
                {
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to save contract via API.");
            }

            var clients = await _apiClient.GetClientsAsync();
            ViewData["Clients"] = new SelectList(clients, "Id", "Name", contract.ClientId);
            return View(contract);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var contract = await _apiClient.GetContractByIdAsync(id.Value);
            if (contract == null) return NotFound();
            
            var clients = await _apiClient.GetClientsAsync();
            ViewData["Clients"] = new SelectList(clients, "Id", "Name", contract.ClientId);
            return View(contract);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Contract contract, IFormFile pdfUpload)
        {
            if (id != contract.Id) return NotFound();

            ModelState.Remove("Client");
            ModelState.Remove("ServiceRequests");
            ModelState.Remove("PdfPath");

            if (pdfUpload != null)
            {
                contract.PdfPath = await _fileService.UploadContractPdfAsync(pdfUpload);
            }
            
            if (ModelState.IsValid)
            {
                var success = await _apiClient.UpdateContractAsync(id, contract);
                if (success)
                {
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to update contract via API.");
            }
            
            var clients = await _apiClient.GetClientsAsync();
            ViewData["Clients"] = new SelectList(clients, "Id", "Name", contract.ClientId);
            return View(contract);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var contract = await _apiClient.GetContractByIdAsync(id.Value);
            if (contract == null) return NotFound();
            return View(contract);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var success = await _apiClient.DeleteContractAsync(id);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", "Failed to delete contract via API.");
            var contract = await _apiClient.GetContractByIdAsync(id);
            return View(contract);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var success = await _apiClient.UpdateContractStatusAsync(id, status);
            if (!success)
            {
                TempData["ErrorMessage"] = "Failed to update status on API.";
            }
            return RedirectToAction(nameof(Details), new { id = id });
        }
    }
}
