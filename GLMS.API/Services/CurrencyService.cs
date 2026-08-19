using Global_Logistics_Management_System.Services.ExchangeRates;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services
{
    /// <summary>
    /// Currency conversion service. Uses a strategy to retrieve FX rates.
    /// </summary>
    public class CurrencyService
    {
        private readonly IExchangeRateProvider _exchangeRateProvider;

        /// <summary>
        /// Creates the currency service.
        /// </summary>
        /// <remarks>
        /// Uses Factory Method to build an Exchange Rate Provider strategy.
        /// </remarks>
        public CurrencyService(IExchangeRateProviderFactory exchangeRateProviderFactory)
        {
            _exchangeRateProvider = exchangeRateProviderFactory.Create();
        }

        /// <summary>
        /// Converts USD cost to ZAR using the current exchange rate strategy.
        /// </summary>
        /// <param name="costUsd">Cost expressed in USD.</param>
        /// <returns>Calculated cost in ZAR.</returns>
        public async Task<decimal> GetZarCostAsync(decimal costUsd)
        {
            var rate = await _exchangeRateProvider.TryGetUsdToZarRateAsync();
            return costUsd * (rate ?? 19.5m);
        }
    }
}
