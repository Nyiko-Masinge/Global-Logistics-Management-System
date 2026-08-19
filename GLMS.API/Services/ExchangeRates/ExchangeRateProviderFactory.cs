using System.Collections.Generic;
using System.Net.Http;

namespace Global_Logistics_Management_System.Services.ExchangeRates
{
    /// <summary>
    /// Factory Method implementation that creates a composite provider with an API strategy and a fallback strategy.
    /// </summary>
    public sealed class ExchangeRateProviderFactory : IExchangeRateProviderFactory
    {
        private readonly HttpClient _httpClient;

        public ExchangeRateProviderFactory(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public IExchangeRateProvider Create()
        {
            return new CompositeExchangeRateProvider(new List<IExchangeRateProvider>
            {
                new ApiExchangeRateProvider(_httpClient),
                new FallbackExchangeRateProvider(19.5m),
            });
        }
    }
}

