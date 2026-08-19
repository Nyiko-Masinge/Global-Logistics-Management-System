using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Repositories;
using Global_Logistics_Management_System.Services;
using Global_Logistics_Management_System.Services.ExchangeRates;
using Global_Logistics_Management_System.Services.Notifications;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Security.Cryptography;
using System.Text;

namespace GLMS.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Configure Serilog early
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .CreateLogger();

            try
            {
                Log.Information("Starting GLMS.API");

                var builder = WebApplication.CreateBuilder(args);

                builder.Host.UseSerilog();

                // Add services to the container.
                builder.Services.AddControllers()
                    .AddJsonOptions(options =>
                    {
                        // Avoid circular reference cycles in JSON serialization
                        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
                    });

                // Database Configuration
                builder.Services.AddDbContext<GLMSDbContext>(options =>
                {
                    if (builder.Environment.IsEnvironment("Testing"))
                    {
                        options.UseInMemoryDatabase("GLMSTestDb");
                    }
                    else
                    {
                        options.UseSqlServer(builder.Configuration.GetConnectionString("GLMSConnection"));
                    }
                });

                // Identity Configuration
                builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
                {
                    options.Password.RequireDigit = false;
                    options.Password.RequiredLength = 6;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Password.RequireUppercase = false;
                })
                .AddEntityFrameworkStores<GLMSDbContext>()
                .AddDefaultTokenProviders();

                // Configure JWT Authentication
                var jwtSettings = builder.Configuration.GetSection("Jwt");
                var keyString = jwtSettings["Key"] ?? builder.Configuration["Jwt__Key"];

                if (string.IsNullOrWhiteSpace(keyString))
                {
                    if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
                    {
                        // Generate an ephemeral random key for dev/testing so the app can run without manual secrets setup.
                        var keyBytes = RandomNumberGenerator.GetBytes(32);
                        keyString = Convert.ToBase64String(keyBytes);
                        Log.Warning("No JWT key configured. Using ephemeral key for Development/Testing. Set 'Jwt:Key' for persistent signing in production.");
                    }
                    else
                    {
                        // Fail fast in non-development environments
                        throw new InvalidOperationException("JWT signing key is not configured. Please set configuration key 'Jwt:Key' via environment variable or user secrets.");
                    }
                }

                var key = Encoding.UTF8.GetBytes(keyString);

                builder.Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings["Issuer"],
                        ValidAudience = jwtSettings["Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(key)
                    };
                });

                // Configure Swagger/OpenAPI with JWT Security
                builder.Services.AddEndpointsApiExplorer();
                builder.Services.AddSwaggerGen(options =>
                {
                    options.SwaggerDoc("v1", new OpenApiInfo
                    {
                        Title = "Global Logistics Management System Web API",
                        Version = "v1"
                    });

                    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Name = "Authorization",
                        Type = SecuritySchemeType.ApiKey,
                        Scheme = "Bearer",
                        BearerFormat = "JWT",
                        In = ParameterLocation.Header,
                        Description = "Enter JWT Bearer token format: Bearer {token}"
                    });

                    options.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            Array.Empty<string>()
                        }
                    });
                });

                // Custom Services
                builder.Services.AddHttpClient();
                builder.Services.AddScoped<IExchangeRateProviderFactory, ExchangeRateProviderFactory>();
                builder.Services.AddScoped<CurrencyService>();
                builder.Services.AddScoped<FileService>();

                builder.Services.AddScoped<IContractRepository, ContractRepository>();
                builder.Services.AddScoped<IServiceRequestRepository, ServiceRequestRepository>();
                builder.Services.AddScoped<IClientRepository, ClientRepository>();

                builder.Services.AddScoped<ContractExpirationNotifier>();
                builder.Services.AddScoped<IContractExpirationObserver, LoggingContractExpirationObserver>();
                builder.Services.AddScoped<IContractService, ContractService>();
                builder.Services.AddScoped<IServiceRequestService, ServiceRequestService>();

                var app = builder.Build();

                // Auto-create DB + apply migrations with retry logic for Docker SQL Server container booting
                using (var scope = app.Services.CreateScope())
                {
                    var services = scope.ServiceProvider;
                    var db = services.GetRequiredService<GLMSDbContext>();

                    if (db.Database.IsRelational())
                    {
                        int retries = 10;
                        while (retries > 0)
                        {
                            try
                            {
                                db.Database.Migrate();
                                Log.Information("Database migrations successfully executed!");

                                // Seed initial data
                                var logger = services.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Program>>();
                                try
                                {
                                    DbInitializer.SeedAsync(services, logger).GetAwaiter().GetResult();
                                }
                                catch (Exception seedEx)
                                {
                                    Log.Error(seedEx, "Seeding failed");
                                }

                                break;
                            }
                            catch (Exception ex)
                            {
                                retries--;
                                if (retries == 0)
                                {
                                    Log.Fatal(ex, "Failed to apply database migrations after maximum retries.");
                                    throw;
                                }
                                Log.Warning(ex, "Database migration failed. Retrying in 5 seconds... ({Retries} attempts remaining)", retries);
                                Thread.Sleep(5000);
                            }
                        }
                    }
                    else
                    {
                        db.Database.EnsureCreated();
                        Log.Information("In-memory database successfully initialized.");
                    }
                }

                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment())
                {
                    app.UseSwagger();
                    app.UseSwaggerUI();
                }

                // Global error handling middleware
                app.UseMiddleware<GlobalErrorHandlingMiddleware>();

                app.UseHttpsRedirection();
                app.UseRouting();

                app.UseAuthentication();
                app.UseAuthorization();

                app.MapControllers();

                app.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application start-up failed");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
