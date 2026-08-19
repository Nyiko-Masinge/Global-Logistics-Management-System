using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services.ExchangeRates
{
    /// <summary>
    /// Exchange-rate strategy backed by a public HTTP API.
    /// </summary>
    public sealed class ApiExchangeRateProvider : IExchangeRateProvider
    {
        private readonly HttpClient _httpClient;

        public ApiExchangeRateProvider(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<decimal?> TryGetUsdToZarRateAsync(CancellationToken cancellationToken = default)
        {
            var response = await _httpClient.GetAsync("https://api.exchangerate-api.com/v4/latest/USD", cancellationToken);
            if (!response.IsSuccessStatusCode) return null;

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(content);

            if (!doc.RootElement.TryGetProperty("rates", out var rates)) return null;
            if (!rates.TryGetProperty("ZAR", out var zarRateElement)) return null;

            return zarRateElement.GetDecimal();
        }
    }
}

