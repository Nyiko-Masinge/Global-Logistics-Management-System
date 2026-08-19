using Global_Logistics_Management_System.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace Global_Logistics_Management_System.Controllers
{
    // Manages user authentication, registration, and role assignment operations via the Web API.
    public class AccountController : Controller
    {
        private readonly GlmsApiClient _apiClient;
        private readonly ILogger<AccountController> _logger;

        public AccountController(GlmsApiClient apiClient, ILogger<AccountController> logger)
        {
            _apiClient = apiClient;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(string email, string password, string fullName, string role, string clientName, string clientRegion, string clientContact)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(fullName))
            {
                ModelState.AddModelError("", "Please fill in all required fields.");
                return View();
            }

            var model = new GlmsApiClient.RegisterModel
            {
                Email = email,
                Password = password,
                FullName = fullName,
                Role = role,
                ClientName = clientName,
                ClientRegion = clientRegion,
                ClientContact = clientContact
            };

            try
            {
                var resp = await _apiClient.RegisterAsync(model);
                if (resp.Success && resp.Data != null)
                {
                    await SignInUserLocallyAsync(resp.Data);
                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError("", resp.Error ?? "Registration failed. Please check the requirements (e.g. password strength).");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error contacting security service: {ex.Message}");
            }

            return View();
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Invalid login attempt.");
                return View();
            }

            try
            {
                var resp = await _apiClient.LoginAsync(email, password);
                if (resp.Success && resp.Data != null)
                {
                    await SignInUserLocallyAsync(resp.Data);
                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError("", resp.Error ?? "Invalid email or password.");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Failed to log in: {ex.Message}");
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            // Remove the JWT cookie as well when logging out
            Response.Cookies.Delete("JwtToken");
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        private async Task SignInUserLocallyAsync(GlmsApiClient.LoginResponse loginResponse)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, loginResponse.Email),
                new Claim(ClaimTypes.Email, loginResponse.Email),
                new Claim(ClaimTypes.Role, loginResponse.Role),
                new Claim("JwtToken", loginResponse.Token),
                new Claim("FullName", loginResponse.FullName)
            };

            if (loginResponse.ClientId.HasValue)
            {
                claims.Add(new Claim("ClientId", loginResponse.ClientId.Value.ToString()));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            // Sign in with cookie authentication
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            // Also set a separate cookie containing the raw JWT so server-side HttpClient can easily read it
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddHours(2)
            };
            Response.Cookies.Append("JwtToken", loginResponse.Token, cookieOptions);

            // Log masked token for debugging (do not log full token in production)
            if (!string.IsNullOrEmpty(loginResponse.Token))
            {
                var t = loginResponse.Token;
                var masked = t.Length > 10 ? t.Substring(0, 6) + "..." + t.Substring(t.Length - 4) : t;
                _logger.LogInformation("User {Email} signed in. JWT (masked): {Token}", loginResponse.Email, masked);
            }
        }
    }
}
