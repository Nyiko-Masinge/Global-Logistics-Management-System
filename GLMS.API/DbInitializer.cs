using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GLMS.API
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider, ILogger logger)
        {
            using var scope = serviceProvider.CreateScope();
            var services = scope.ServiceProvider;
            var context = services.GetRequiredService<GLMSDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Ensure DB created
            await context.Database.EnsureCreatedAsync();

            // Roles
            var roles = new[] { "Admin", "Client" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Admin user
            var adminEmail = "admin@glms.local";
            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, FullName = "Administrator" };
                var result = await userManager.CreateAsync(admin, "AdminPassword123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, "Admin");
                    logger.LogInformation("Seeded admin user");
                }
                else
                {
                    logger.LogWarning("Failed to create admin user: {Errors}", string.Join(";", result.Errors.Select(e => e.Description)));
                }
            }

            // Optional sample client
            if (!context.Clients.Any())
            {
                context.Clients.Add(new Client { Name = "Sample Client", Region = "Global", ContactDetails = "contact@sample.com" });
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded sample client");
            }
        }
    }
}
