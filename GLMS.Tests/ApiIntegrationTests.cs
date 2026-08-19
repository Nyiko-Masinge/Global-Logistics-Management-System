using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using GLMS.API.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace GLMS.Tests
{
    public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<GLMS.API.Program>>
    {
        private readonly WebApplicationFactory<GLMS.API.Program> _factory;

        public ApiIntegrationTests(WebApplicationFactory<GLMS.API.Program> factory)
        {
            // Configure the factory to use Testing environment so InMemory DB is selected
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
            });
        }

        private async Task<(string Token, int? ClientId)> RegisterAndLoginUserAsync(HttpClient client, string email, string password, string role)
        {
            var regModel = new AuthApiController.RegisterModel
            {
                Email = email,
                Password = password,
                FullName = "Test User " + role,
                Role = role,
                ClientName = role == "Client" ? "Test Client Company" : null,
                ClientRegion = role == "Client" ? "Europe" : null,
                ClientContact = role == "Client" ? "test@client.com" : null
            };

            await client.PostAsJsonAsync("api/authapi/register", regModel);

            var loginModel = new AuthApiController.LoginModel
            {
                Email = email,
                Password = password
            };

            var loginResponse = await client.PostAsJsonAsync("api/authapi/login", loginModel);
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var result = await loginResponse.Content.ReadFromJsonAsync<AuthApiController.LoginResponse>();
            Assert.NotNull(result);
            Assert.False(string.IsNullOrEmpty(result.Token));

            return (result.Token, result.ClientId);
        }

        [Fact]
        public async Task TestFullSecurityAndWorkflow()
        {
            var client = _factory.CreateClient();

            // 1. Unauthenticated endpoints should return 401 Unauthorized
            var getContractsResponse = await client.GetAsync("api/contractsapi");
            Assert.Equal(HttpStatusCode.Unauthorized, getContractsResponse.StatusCode);

            // 2. Register & Login as Admin
            var (adminToken, _) = await RegisterAndLoginUserAsync(client, "admin@glms.com", "Password123!", "Admin");

            // 3. Register & Login as Client
            var (clientToken, clientId) = await RegisterAndLoginUserAsync(client, "client@glms.com", "Password123!", "Client");
            Assert.NotNull(clientId);
            Assert.True(clientId.Value > 0);

            // Setup Admin Authentication header
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            // 4. Admin creates a Contract for the registered Client
            var contract = new Contract
            {
                ClientId = clientId.Value,
                StartDate = DateTime.UtcNow.AddDays(-1),
                EndDate = DateTime.UtcNow.AddDays(30),
                ServiceLevel = "Premium",
                Status = "Draft",
                PdfPath = "/contracts/alpha_contract.pdf"
            };
            var createContractResponse = await client.PostAsJsonAsync("api/contractsapi", contract);
            Assert.Equal(HttpStatusCode.Created, createContractResponse.StatusCode);
            var createdContract = await createContractResponse.Content.ReadFromJsonAsync<Contract>();
            Assert.NotNull(createdContract);
            Assert.Equal("Draft", createdContract.Status);

            // 5. Admin patches Contract status (Approve it)
            var patchResponse = await client.PatchAsJsonAsync($"api/contractsapi/{createdContract.Id}/status", "Active");
            Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

            // Verify status has updated to Active
            var getSingleContractResponse = await client.GetAsync($"api/contractsapi/{createdContract.Id}");
            Assert.Equal(HttpStatusCode.OK, getSingleContractResponse.StatusCode);
            var patchedContract = await getSingleContractResponse.Content.ReadFromJsonAsync<Contract>();
            Assert.NotNull(patchedContract);
            Assert.Equal("Active", patchedContract.Status);

            // 6. Client cannot create a Contract (should receive 403 Forbidden)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", clientToken);
            var clientCreateContractResponse = await client.PostAsJsonAsync("api/contractsapi", new Contract
            {
                ClientId = clientId.Value,
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddDays(10),
                ServiceLevel = "Standard"
            });
            Assert.Equal(HttpStatusCode.Forbidden, clientCreateContractResponse.StatusCode);

            // 7. Client submits a service request under their approved contract (cost validation of currency exchange logic)
            var serviceRequest = new ServiceRequest
            {
                ContractId = createdContract.Id,
                Description = "Shipment of electronics via sea cargo",
                CostUSD = 1200.00m,
                Status = "Pending"
            };

            var createRequestResponse = await client.PostAsJsonAsync("api/servicerequestsapi", serviceRequest);
            Assert.Equal(HttpStatusCode.Created, createRequestResponse.StatusCode);
            var createdRequest = await createRequestResponse.Content.ReadFromJsonAsync<ServiceRequest>();
            Assert.NotNull(createdRequest);
            Assert.Equal(1200.00m, createdRequest.CostUSD);
            Assert.Equal("Pending", createdRequest.Status);
        }
    }
}
