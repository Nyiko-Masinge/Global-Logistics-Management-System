using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services.Notifications
{
    /// <summary>
    /// Subject/publisher for contract expiration events.
    /// </summary>
    public sealed class ContractExpirationNotifier
    {
        private readonly IEnumerable<IContractExpirationObserver> _observers;
        private readonly ILogger<ContractExpirationNotifier> _logger;

        public ContractExpirationNotifier(IEnumerable<IContractExpirationObserver> observers, ILogger<ContractExpirationNotifier> logger)
        {
            _observers = observers;
            _logger = logger;
        }

        public async Task NotifyAsync(IReadOnlyList<int> expiredContractIds, CancellationToken cancellationToken = default)
        {
            if (expiredContractIds.Count == 0) return;

            foreach (var observer in _observers)
            {
                try
                {
                    await observer.OnContractsExpiredAsync(expiredContractIds, cancellationToken);
                }
                catch (System.Exception ex)
                {
                    _logger.LogError(ex, "Contract expiration observer failed.");
                }
            }
        }
    }
}

