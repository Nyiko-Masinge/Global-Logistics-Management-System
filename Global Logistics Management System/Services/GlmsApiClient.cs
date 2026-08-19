using Global_Logistics_Management_System.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;

namespace Global_Logistics_Management_System.Services
{
    public class GlmsApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly string _baseUrl;
        private readonly ILogger<GlmsApiClient> _logger;

        public GlmsApiClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor, IConfiguration configuration, ILogger<GlmsApiClient> logger)
        {
            _httpClient = httpClient;
            _httpContextAccessor = httpContextAccessor;
            _baseUrl = configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5000";
            _httpClient.BaseAddress = new Uri(_baseUrl);
            _logger = logger;
        }

        private void AddAuthHeader()
        {
            // Clear previous header to avoid leaking between requests
            _httpClient.DefaultRequestHeaders.Authorization = null;

            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
            {
                _logger.LogDebug("No HttpContext available when trying to add auth header.");
                return;
            }

            // First try to read token from authenticated user's claims (set on sign-in)
            var token = httpContext.User?.FindFirst("JwtToken")?.Value;

            // If not present in claims, try reading the cookie where we also store the JWT after login
            if (string.IsNullOrEmpty(token))
            {
                httpContext.Request.Cookies.TryGetValue("JwtToken", out var cookieToken);
                token = cookieToken;
            }

            if (!string.IsNullOrEmpty(token))
            {
                // Mask token for logs
                var masked = token.Length > 10 ? token.Substring(0, 6) + "..." + token.Substring(token.Length - 4) : token;
                _logger.LogDebug("Adding Authorization header with JWT token (masked): {Token}", masked);
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                _logger.LogDebug("No JWT token found in claims or cookies; not attaching Authorization header.");
            }
        }

        #region Helper ApiResponse

        public record ApiResponse<T>(T? Data, bool Success, string? Error = null);

        #endregion

        #region Authentication

        public class LoginModel
        {
            public string Email { get; set; } = null!;
            public string Password { get; set; } = null!;
        }

        public class RegisterModel
        {
            public string Email { get; set; } = null!;
            public string Password { get; set; } = null!;
            public string FullName { get; set; } = null!;
            public string Role { get; set; } = "Client";
            public string? ClientName { get; set; }
            public string? ClientRegion { get; set; }
            public string? ClientContact { get; set; }
        }

        public class LoginResponse
        {
            public string Token { get; set; } = null!;
            public string Email { get; set; } = null!;
            public string FullName { get; set; } = null!;
            public string Role { get; set; } = null!;
            public int? ClientId { get; set; }
        }

        public async Task<ApiResponse<LoginResponse>> LoginAsync(string email, string password)
        {
            var response = await _httpClient.PostAsJsonAsync("api/authapi/login", new LoginModel { Email = email, Password = password });
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<LoginResponse>();
                return new ApiResponse<LoginResponse>(data, true, null);
            }

            var error = await TryReadErrorAsync(response);
            return new ApiResponse<LoginResponse>(null, false, error);
        }

        public async Task<ApiResponse<LoginResponse>> RegisterAsync(RegisterModel model)
        {
            var response = await _httpClient.PostAsJsonAsync("api/authapi/register", model);
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<LoginResponse>();
                return new ApiResponse<LoginResponse>(data, true, null);
            }

            var error = await TryReadErrorAsync(response);
            return new ApiResponse<LoginResponse>(null, false, error);
        }

        private static async Task<string?> TryReadErrorAsync(HttpResponseMessage response)
        {
            try
            {
                var text = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(text)) return response.ReasonPhrase;

                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(text);
                    var root = doc.RootElement;

                    if (root.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        // Standard ASP.NET Core validation response contains 'errors' object
                        if (root.TryGetProperty("errors", out var errorsElem) && errorsElem.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            var messages = new List<string>();
                            foreach (var prop in errorsElem.EnumerateObject())
                            {
                                if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                                {
                                    foreach (var item in prop.Value.EnumerateArray())
                                    {
                                        messages.Add($"{prop.Name}: {item.GetString()}");
                                    }
                                }
                            }
                            if (messages.Any()) return string.Join("; ", messages);
                        }

                        // If there's a 'title' or 'message' property, return it
                        if (root.TryGetProperty("title", out var titleElem)) return titleElem.GetString();
                        if (root.TryGetProperty("message", out var msgElem)) return msgElem.GetString();

                        // Otherwise return the raw JSON text truncated
                        return text.Length > 1000 ? text.Substring(0, 1000) + "..." : text;
                    }
                    else if (root.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        // Some APIs return an array of error strings
                        var messages = new List<string>();
                        foreach (var item in root.EnumerateArray())
                        {
                            if (item.ValueKind == System.Text.Json.JsonValueKind.String)
                            {
                                messages.Add(item.GetString()!);
                            }
                            else
                            {
                                messages.Add(item.ToString());
                            }
                        }
                        if (messages.Any()) return string.Join("; ", messages);
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                    // Not JSON - fall back to raw text
                }

                return text.Trim();
            }
            catch
            {
                return response.ReasonPhrase;
            }
        }

        #endregion

        #region Clients

        public async Task<List<Client>> GetClientsAsync()
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync("api/clientsapi");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response.IsSuccessStatusCode) return new List<Client>();

            var result = await response.Content.ReadFromJsonAsync<List<Client>>();
            return result ?? new List<Client>();
        }

        public async Task<Client?> GetClientByIdAsync(int id)
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync($"api/clientsapi/{id}");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response.IsSuccessStatusCode) return null;

            return await response.Content.ReadFromJsonAsync<Client>();
        }

        public async Task<Client?> CreateClientAsync(Client client)
        {
            AddAuthHeader();
            var response = await _httpClient.PostAsJsonAsync("api/clientsapi", client);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response.IsSuccessStatusCode) return null;

            return await response.Content.ReadFromJsonAsync<Client>();
        }

        public async Task<bool> UpdateClientAsync(int id, Client client)
        {
            AddAuthHeader();
            var response = await _httpClient.PutAsJsonAsync($"api/clientsapi/{id}", client);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteClientAsync(int id)
        {
            AddAuthHeader();
            var response = await _httpClient.DeleteAsync($"api/clientsapi/{id}");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            return response.IsSuccessStatusCode;
        }

        #endregion

        #region Contracts

        public class ContractsPagedResponse
        {
            public List<Contract> Items { get; set; } = new List<Contract>();
            public int TotalCount { get; set; }
            public int Page { get; set; }
            public int PageSize { get; set; }
        }

        public async Task<List<Contract>> GetContractsAsync(DateTime? startDate = null, DateTime? endDate = null, string? status = null, int? page = null, int? pageSize = null)
        {
            AddAuthHeader();
            var queryParams = new List<string>();
            if (startDate.HasValue) queryParams.Add($"startDate={startDate.Value:o}");
            if (endDate.HasValue) queryParams.Add($"endDate={endDate.Value:o}");
            if (!string.IsNullOrEmpty(status)) queryParams.Add($"status={Uri.EscapeDataString(status)}");
            if (page.HasValue) queryParams.Add($"page={page.Value}");
            if (pageSize.HasValue) queryParams.Add($"pageSize={pageSize.Value}");

            var url = "api/contractsapi";
            if (queryParams.Any()) url += "?" + string.Join("&", queryParams);

            // If paged, try to read paged response
            if (page.HasValue && pageSize.HasValue)
            {
                var response = await _httpClient.GetAsync(url);
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    throw new ApiUnauthorizedException();
                }
                if (!response.IsSuccessStatusCode) return new List<Contract>();

                var paged = await response.Content.ReadFromJsonAsync<ContractsPagedResponse>();
                return paged?.Items ?? new List<Contract>();
            }

            var response2 = await _httpClient.GetAsync(url);
            if (response2.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response2.IsSuccessStatusCode) return new List<Contract>();

            return await response2.Content.ReadFromJsonAsync<List<Contract>>() ?? new List<Contract>();
        }

        public async Task<Contract?> GetContractByIdAsync(int id)
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync($"api/contractsapi/{id}");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response.IsSuccessStatusCode) return null;

            return await response.Content.ReadFromJsonAsync<Contract>();
        }

        public async Task<Contract?> CreateContractAsync(Contract contract)
        {
            AddAuthHeader();
            var response = await _httpClient.PostAsJsonAsync("api/contractsapi", contract);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response.IsSuccessStatusCode) return null;

            return await response.Content.ReadFromJsonAsync<Contract>();
        }

        public async Task<bool> UpdateContractAsync(int id, Contract contract)
        {
            AddAuthHeader();
            var response = await _httpClient.PutAsJsonAsync($"api/contractsapi/{id}", contract);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateContractStatusAsync(int id, string status)
        {
            AddAuthHeader();
            var response = await _httpClient.PatchAsJsonAsync($"api/contractsapi/{id}/status", status);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteContractAsync(int id)
        {
            AddAuthHeader();
            var response = await _httpClient.DeleteAsync($"api/contractsapi/{id}");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            return response.IsSuccessStatusCode;
        }

        #endregion

        #region Service Requests

        public async Task<List<ServiceRequest>> GetServiceRequestsAsync()
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync("api/servicerequestsapi");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response.IsSuccessStatusCode) return new List<ServiceRequest>();

            var result = await response.Content.ReadFromJsonAsync<List<ServiceRequest>>();
            return result ?? new List<ServiceRequest>();
        }

        public async Task<ServiceRequest?> GetServiceRequestByIdAsync(int id)
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync($"api/servicerequestsapi/{id}");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response.IsSuccessStatusCode) return null;

            return await response.Content.ReadFromJsonAsync<ServiceRequest>();
        }

        public async Task<ServiceRequest?> CreateServiceRequestAsync(ServiceRequest request)
        {
            AddAuthHeader();
            var response = await _httpClient.PostAsJsonAsync("api/servicerequestsapi", request);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            if (!response.IsSuccessStatusCode) return null;

            return await response.Content.ReadFromJsonAsync<ServiceRequest>();
        }

        public async Task<bool> UpdateServiceRequestAsync(int id, ServiceRequest request)
        {
            AddAuthHeader();
            var response = await _httpClient.PutAsJsonAsync($"api/servicerequestsapi/{id}", request);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteServiceRequestAsync(int id)
        {
            AddAuthHeader();
            var response = await _httpClient.DeleteAsync($"api/servicerequestsapi/{id}");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                throw new ApiUnauthorizedException();
            }
            return response.IsSuccessStatusCode;
        }

        #endregion
    }
}
