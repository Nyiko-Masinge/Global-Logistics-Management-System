using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Controllers
{
    // Handles the primary dashboard logic, dynamically loading statistics from the Web API via GlmsApiClient.
    [Authorize]
    public class HomeController : Controller
    {
        private readonly GlmsApiClient _apiClient;

        public HomeController(GlmsApiClient apiClient)
        {
            _apiClient = apiClient;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var isClient = User.IsInRole("Client");
                var clientIdClaim = User.FindFirst("ClientId")?.Value;

                if (User.IsInRole("Admin"))
                {
                    var clients = await _apiClient.GetClientsAsync();
                    var contracts = await _apiClient.GetContractsAsync();
                    var requests = await _apiClient.GetServiceRequestsAsync();
                    var expiringSoon = contracts
                        .Where(c => c.Status == "Active" && c.EndDate <= DateTime.UtcNow.AddDays(7))
                        .ToList();

                    ViewBag.TotalClients = clients.Count;
                    ViewBag.TotalContracts = contracts.Count;
                    ViewBag.TotalRequests = requests.Count;
                    ViewBag.ExpiringSoonAlerts = expiringSoon;
                    ViewBag.Role = "Admin";
                }
                else
                {
                    int clientId = 0;
                    if (!string.IsNullOrEmpty(clientIdClaim) && int.TryParse(clientIdClaim, out var parsedClientId))
                    {
                        clientId = parsedClientId;
                    }

                    // API already applies role filtering for active/owned resources
                    var contracts = await _apiClient.GetContractsAsync();
                    var requests = await _apiClient.GetServiceRequestsAsync();

                    var activeContractsCount = contracts.Count(c => c.Status == "Active");
                    var openRequestsCount = requests.Count(sr => sr.Status != "Completed");
                    var expiringSoon = contracts
                        .Where(c => c.EndDate <= DateTime.UtcNow.AddDays(14))
                        .ToList();

                    ViewBag.ActiveContracts = activeContractsCount;
                    ViewBag.OpenRequests = openRequestsCount;
                    ViewBag.ExpiringSoonAlerts = expiringSoon;
                    ViewBag.Role = "Client";
                }

                return View();
            }
            catch (ApiUnauthorizedException)
            {
                // Token missing/expired or unauthorized: force re-login
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction("Login", "Account");
            }
            catch (Exception ex)
            {
                // Unexpected errors - show Error view
                ViewBag.ErrorMessage = ex.Message;
                return View("Error");
            }
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            var exceptionHandlerPathFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            if (exceptionHandlerPathFeature?.Error != null)
            {
                ViewBag.ErrorMessage = exceptionHandlerPathFeature.Error.Message;
            }
            return View();
        }
    }
}
