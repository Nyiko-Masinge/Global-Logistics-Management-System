using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Services;
using Global_Logistics_Management_System.ViewModels.ServiceRequests;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace Global_Logistics_Management_System.Controllers
{
    [Authorize]
    // MVC controller for service request screens.
    // Proxying operations to the Web API via GlmsApiClient.
    public class ServiceRequestsController : Controller
    {
        private readonly GlmsApiClient _apiClient;

        public ServiceRequestsController(GlmsApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<IActionResult> Index()
        {
            var requests = await _apiClient.GetServiceRequestsAsync();
            return View(requests);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var request = await _apiClient.GetServiceRequestByIdAsync(id.Value);
            if (request == null) return NotFound();

            return View(request);
        }

        public async Task<IActionResult> Create(int? contractId)
        {
            var contracts = await _apiClient.GetContractsAsync();
            var validContracts = contracts.Where(c => c.Status != "Expired" && c.Status != "OnHold").ToList();

            var vm = new ServiceRequestCreateViewModel
            {
                ContractId = contractId
            };

            vm.Contracts.Add(new SelectListItem
            {
                Value = string.Empty,
                Text = "Select a contract…",
                Selected = contractId == null
            });

            vm.Contracts.AddRange(validContracts.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = $"{(c.Client?.Name ?? "Unknown Client")} — {c.ServiceLevel ?? "Service"} ({c.StartDate:dd MMM yyyy} → {c.EndDate:dd MMM yyyy}) (CT-{c.Id})"
            }));

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceRequestCreateViewModel vm)
        {
            try
            {
                if (!ModelState.IsValid) return await RebuildCreateViewModelAsync(vm);
                if (!vm.ContractId.HasValue) return await RebuildCreateViewModelAsync(vm);

                var contract = await _apiClient.GetContractByIdAsync(vm.ContractId.Value);
                if (contract == null) return NotFound();

                var serviceRequest = new ServiceRequest
                {
                    ContractId = vm.ContractId.Value,
                    Description = vm.Description,
                    CostUSD = vm.CostUSD,
                    Status = vm.Status ?? "Pending"
                };

                var created = await _apiClient.CreateServiceRequestAsync(serviceRequest);
                if (created != null)
                {
                    return RedirectToAction(nameof(Index));
                }
                
                ModelState.AddModelError("", "Failed to create service request via API.");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
            }

            return await RebuildCreateViewModelAsync(vm);
        }

        private async Task<IActionResult> RebuildCreateViewModelAsync(ServiceRequestCreateViewModel vm)
        {
            var contracts = await _apiClient.GetContractsAsync();
            var validContracts = contracts.Where(c => c.Status != "Expired" && c.Status != "OnHold").ToList();

            vm.Contracts = new List<SelectListItem>
            {
                new()
                {
                    Value = string.Empty,
                    Text = "Select a contract…",
                    Selected = !vm.ContractId.HasValue
                }
            };

            vm.Contracts.AddRange(validContracts.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = $"{(c.Client?.Name ?? "Unknown Client")} — {c.ServiceLevel ?? "Service"} ({c.StartDate:dd MMM yyyy} → {c.EndDate:dd MMM yyyy}) (CT-{c.Id})",
                Selected = vm.ContractId.HasValue && c.Id == vm.ContractId.Value
            }));

            return View("Create", vm);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var request = await _apiClient.GetServiceRequestByIdAsync(id.Value);
            if (request == null) return NotFound();

            var contracts = await _apiClient.GetContractsAsync();
            ViewData["Contracts"] = new SelectList(contracts, "Id", "Id", request.ContractId);
            return View(request);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, ServiceRequest request)
        {
            if (id != request.Id) return NotFound();

            ModelState.Remove("Contract");

            if (ModelState.IsValid)
            {
                var success = await _apiClient.UpdateServiceRequestAsync(id, request);
                if (success)
                {
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to update service request via API.");
            }

            var contracts = await _apiClient.GetContractsAsync();
            ViewData["Contracts"] = new SelectList(contracts, "Id", "Id", request.ContractId);
            return View(request);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var request = await _apiClient.GetServiceRequestByIdAsync(id.Value);
            if (request == null) return NotFound();
            return View(request);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var success = await _apiClient.DeleteServiceRequestAsync(id);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", "Failed to delete service request via API.");
            var request = await _apiClient.GetServiceRequestByIdAsync(id);
            return View(request);
        }
    }
}
