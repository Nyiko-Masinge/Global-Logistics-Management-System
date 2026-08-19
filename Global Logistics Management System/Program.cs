using Global_Logistics_Management_System.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using System.Linq;

namespace Global_Logistics_Management_System
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var mvcBuilder = builder.Services.AddControllersWithViews();

            // Ensure the MVC app does not accidentally load controllers from the API assembly (GLMS.API)
            // This prevents the runtime from trying to activate API controllers in the MVC process where Identity services are not registered.
            mvcBuilder.ConfigureApplicationPartManager(apm =>
            {
                var part = apm.ApplicationParts.FirstOrDefault(p => p.Name == "GLMS.API");
                if (part != null) apm.ApplicationParts.Remove(part);
            });

            // Cookie Authentication
            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Account/Login";
                    options.AccessDeniedPath = "/Home/Error";
                });

            // Context access to fetch user claims (like the JWT token) in other services
            builder.Services.AddHttpContextAccessor();

            // Typed HttpClient for the API Client
            builder.Services.AddHttpClient<GlmsApiClient>();

            // File uploading service stays local on MVC frontend
            builder.Services.AddScoped<FileService>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}