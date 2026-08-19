using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services.Notifications
{
    /// <summary>
    /// Observer interface used to react to contract expiration events.
    /// </summary>
    public interface IContractExpirationObserver
    {
        /// <summary>
        /// Called when one or more contracts were expired by the system.
        /// </summary>
        Task OnContractsExpiredAsync(IReadOnlyList<int> expiredContractIds, CancellationToken cancellationToken = default);
    }
}

