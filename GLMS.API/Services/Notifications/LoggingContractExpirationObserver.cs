using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services.Notifications
{
    /// <summary>
    /// Observer implementation that logs contract expiration events.
    /// </summary>
    public sealed class LoggingContractExpirationObserver : IContractExpirationObserver
    {
        private readonly ILogger<LoggingContractExpirationObserver> _logger;

        public LoggingContractExpirationObserver(ILogger<LoggingContractExpirationObserver> logger)
        {
            _logger = logger;
        }

        public Task OnContractsExpiredAsync(IReadOnlyList<int> expiredContractIds, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Expired {Count} contract(s): {ContractIds}", expiredContractIds.Count, expiredContractIds);
            return Task.CompletedTask;
        }
    }
}

