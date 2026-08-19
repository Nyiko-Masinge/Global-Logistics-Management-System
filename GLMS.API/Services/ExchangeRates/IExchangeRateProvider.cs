using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services.ExchangeRates
{
    /// <summary>
    /// Strategy interface for retrieving FX rates.
    /// </summary>
    public interface IExchangeRateProvider
    {
        Task<decimal?> TryGetUsdToZarRateAsync(CancellationToken cancellationToken = default);
    }
}

