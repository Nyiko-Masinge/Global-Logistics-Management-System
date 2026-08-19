using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Controllers
{
    // Handles administrative CRUD operations for the Client entities by proxying requests to the Web API.
    [Authorize(Roles = "Admin")]
    public class ClientsController : Controller
    {
        private readonly GlmsApiClient _apiClient;

        public ClientsController(GlmsApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<IActionResult> Index()
        {
            var clients = await _apiClient.GetClientsAsync();
            return View(clients);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Client client)
        {
            if (ModelState.IsValid)
            {
                var created = await _apiClient.CreateClientAsync(client);
                if (created != null)
                {
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to create client.");
            }
            return View(client);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var client = await _apiClient.GetClientByIdAsync(id.Value);
            if (client == null) return NotFound();
            return View(client);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var client = await _apiClient.GetClientByIdAsync(id.Value);
            if (client == null) return NotFound();
            return View(client);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Client client)
        {
            if (id != client.Id) return NotFound();

            if (ModelState.IsValid)
            {
                var success = await _apiClient.UpdateClientAsync(id, client);
                if (success)
                {
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to update client.");
            }
            return View(client);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var client = await _apiClient.GetClientByIdAsync(id.Value);
            if (client == null) return NotFound();
            return View(client);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var success = await _apiClient.DeleteClientAsync(id);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", "Failed to delete client.");
            var client = await _apiClient.GetClientByIdAsync(id);
            return View(client);
        }
    }
}
