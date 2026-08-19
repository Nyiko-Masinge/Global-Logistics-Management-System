using Global_Logistics_Management_System.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Repositories
{
    /// <summary>
    /// Repository abstraction for Contract persistence and query composition.
    /// Encapsulates EF Core details (includes/tracking) behind an interface.
    /// </summary>
    public interface IContractRepository
    {
        /// <summary>
        /// Returns a base query for contracts, including related Client.
        /// </summary>
        IQueryable<Contract> QueryWithClient();

        /// <summary>
        /// Loads a contract by id including related Client.
        /// </summary>
        Task<Contract?> GetByIdWithClientAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Persists a new contract.
        /// </summary>
        Task AddAsync(Contract contract, CancellationToken cancellationToken = default);

        /// <summary>
        /// Persists updates to an existing contract.
        /// </summary>
        Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a contract by id if it exists.
        /// </summary>
        Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Marks any contracts with EndDate &lt; today as Expired (best-effort).
        /// </summary>
        Task<IReadOnlyList<int>> ExpireEndedContractsAsync(DateTime today, CancellationToken cancellationToken = default);
    }
}

