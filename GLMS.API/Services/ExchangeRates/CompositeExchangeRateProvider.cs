using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services.ExchangeRates
{
    /// <summary>
    /// Composite strategy: tries providers in order and returns the first successful rate.
    /// </summary>
    public sealed class CompositeExchangeRateProvider : IExchangeRateProvider
    {
        private readonly IReadOnlyList<IExchangeRateProvider> _providers;

        public CompositeExchangeRateProvider(IReadOnlyList<IExchangeRateProvider> providers)
        {
            _providers = providers;
        }

        public async Task<decimal?> TryGetUsdToZarRateAsync(CancellationToken cancellationToken = default)
        {
            foreach (var provider in _providers)
            {
                try
                {
                    var rate = await provider.TryGetUsdToZarRateAsync(cancellationToken);
                    if (rate.HasValue) return rate.Value;
                }
                catch
                {
                    // Intentionally ignore and fall through to next provider.
                }
            }

            return null;
        }
    }
}

