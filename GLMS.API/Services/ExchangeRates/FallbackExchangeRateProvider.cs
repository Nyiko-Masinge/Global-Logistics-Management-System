using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services.ExchangeRates
{
    /// <summary>
    /// Exchange-rate strategy that returns a fixed fallback rate.
    /// </summary>
    public sealed class FallbackExchangeRateProvider : IExchangeRateProvider
    {
        private readonly decimal _usdToZar;

        public FallbackExchangeRateProvider(decimal usdToZar)
        {
            _usdToZar = usdToZar;
        }

        public Task<decimal?> TryGetUsdToZarRateAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<decimal?>(_usdToZar);
        }
    }
}

