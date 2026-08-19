using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Repositories;
using Global_Logistics_Management_System.Services.Notifications;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services
{
    /// <summary>
    /// Service layer for contract business rules (filtering, lifecycle updates).
    /// </summary>
    public class ContractService : IContractService
    {
        private readonly IContractRepository _contracts;
        private readonly ContractExpirationNotifier _expirationNotifier;

        /// <summary>
        /// Creates the contract service.
        /// </summary>
        /// <remarks>
        /// This class is the Service Layer; data access is delegated to the Repository.
        /// Contract expiration notifications are published via an Observer-style notifier.
        /// </remarks>
        public ContractService(IContractRepository contracts, ContractExpirationNotifier expirationNotifier)
        {
            _contracts = contracts;
            _expirationNotifier = expirationNotifier;
        }

        /// <summary>
        /// Returns all contracts and ensures expired contracts are updated first.
        /// </summary>
        public async Task<List<Contract>> GetAllContractsAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            await UpdateExpirationsAsync(cancellationToken); // Auto check Expirations
            return await _contracts.QueryWithClient().ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Loads a contract by id (including its Client) after refreshing expirations.
        /// </summary>
        public async Task<Contract?> GetContractByIdAsync(int id, System.Threading.CancellationToken cancellationToken = default)
        {
            await UpdateExpirationsAsync(cancellationToken);
            return await _contracts.GetByIdWithClientAsync(id, cancellationToken);
        }

        /// <summary>
        /// Persists a new contract.
        /// </summary>
        public Task CreateContractAsync(Contract contract, System.Threading.CancellationToken cancellationToken = default)
        {
            return _contracts.AddAsync(contract, cancellationToken);
        }

        /// <summary>
        /// Persists edits to an existing contract.
        /// </summary>
        public Task UpdateContractAsync(Contract contract, System.Threading.CancellationToken cancellationToken = default)
        {
            return _contracts.UpdateAsync(contract, cancellationToken);
        }

        /// <summary>
        /// Deletes a contract by id if it exists.
        /// </summary>
        public Task DeleteContractAsync(int id, System.Threading.CancellationToken cancellationToken = default)
        {
            return _contracts.DeleteByIdAsync(id, cancellationToken);
        }

        // Keeps expiration logic centralized and triggers observers when updates occur.
        private async Task UpdateExpirationsAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            var expiredContractIds = await _contracts.ExpireEndedContractsAsync(DateTime.Today, cancellationToken);
            await _expirationNotifier.NotifyAsync(expiredContractIds, cancellationToken);
        }

        /// <summary>
        /// Returns a composable query for UI filtering (date range, status).
        /// </summary>
        public IQueryable<Contract> GetFilteredContracts(DateTime? startDate, DateTime? endDate, string? status)
        {
            var query = _contracts.QueryWithClient();

            if (startDate.HasValue)
                query = query.Where(c => c.StartDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(c => c.EndDate <= endDate.Value);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(c => c.Status == status);

            return query;
        }
    }
}
