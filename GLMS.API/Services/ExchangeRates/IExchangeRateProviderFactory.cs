namespace Global_Logistics_Management_System.Services.ExchangeRates
{
    /// <summary>
    /// Factory Method abstraction for building an exchange-rate provider strategy.
    /// </summary>
    public interface IExchangeRateProviderFactory
    {
        IExchangeRateProvider Create();
    }
}

