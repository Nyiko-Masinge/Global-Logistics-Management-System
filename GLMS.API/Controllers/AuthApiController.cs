using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace GLMS.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthApiController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly GLMSDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthApiController> _logger;

        public AuthApiController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            GLMSDbContext context,
            IConfiguration configuration,
            ILogger<AuthApiController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public class RegisterModel
        {
            public string Email { get; set; } = null!;
            public string Password { get; set; } = null!;
            public string FullName { get; set; } = null!;
            public string Role { get; set; } = "Client"; // Admin or Client
            public string? ClientName { get; set; }
            public string? ClientRegion { get; set; }
            public string? ClientContact { get; set; }
        }

        public class LoginModel
        {
            public string Email { get; set; } = null!;
            public string Password { get; set; } = null!;
        }

        public class LoginResponse
        {
            public string Token { get; set; } = null!;
            public string Email { get; set; } = null!;
            public string FullName { get; set; } = null!;
            public string Role { get; set; } = null!;
            public int? ClientId { get; set; }
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            if (!ModelState.IsValid)
            {
                // Log ModelState errors for debugging
                foreach (var kvp in ModelState)
                {
                    var key = kvp.Key;
                    var state = kvp.Value;
                    foreach (var err in state.Errors)
                    {
                        _logger.LogWarning("ModelState error for {Field}: {Error}", key, err.ErrorMessage);
                    }
                }

                return BadRequest(ModelState);
            }

            // Create roles if they don't exist
            if (!await _roleManager.RoleExistsAsync("Admin")) await _roleManager.CreateAsync(new IdentityRole("Admin"));
            if (!await _roleManager.RoleExistsAsync("Client")) await _roleManager.CreateAsync(new IdentityRole("Client"));

            var user = new ApplicationUser { UserName = model.Email, Email = model.Email, FullName = model.FullName };

            if (model.Role == "Client")
            {
                var clientName = model.ClientName;
                if (string.IsNullOrEmpty(clientName)) clientName = model.FullName + " Logistics";

                var newClient = new Client 
                { 
                    Name = clientName, 
                    Region = model.ClientRegion ?? "Global", 
                    ContactDetails = model.ClientContact ?? model.Email 
                };

                _context.Clients.Add(newClient);
                await _context.SaveChangesAsync();

                user.ClientId = newClient.Id;
            }

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, model.Role);

                // Automatically generate token on registration for smooth UX
                var token = await GenerateJwtTokenAsync(user);
                return Ok(new LoginResponse
                {
                    Token = token,
                    Email = user.Email,
                    FullName = user.FullName,
                    Role = model.Role,
                    ClientId = user.ClientId
                });
            }

            // Log identity errors for debugging
            foreach (var error in result.Errors)
            {
                _logger.LogWarning("Identity create user error: {Error}", error.Description);
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return BadRequest(ModelState);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null) return Unauthorized(new { message = "Invalid credentials" });

            var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, false);
            if (result.Succeeded)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? "Client";
                var token = await GenerateJwtTokenAsync(user);

                return Ok(new LoginResponse
                {
                    Token = token,
                    Email = user.Email ?? model.Email,
                    FullName = user.FullName ?? string.Empty,
                    Role = role,
                    ClientId = user.ClientId
                });
            }

            return Unauthorized(new { message = "Invalid credentials" });
        }

        private async Task<string> GenerateJwtTokenAsync(ApplicationUser user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"] ?? "SuperSecretKey12345678901234567890123456789012"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "Client";

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Email ?? user.UserName ?? string.Empty),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Role, role),
                new Claim("FullName", user.FullName ?? string.Empty)
            };

            if (user.ClientId.HasValue)
            {
                claims.Add(new Claim("ClientId", user.ClientId.Value.ToString()));
            }

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["DurationInMinutes"] ?? "120")),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
