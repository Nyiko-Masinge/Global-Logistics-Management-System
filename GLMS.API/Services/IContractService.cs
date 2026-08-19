using Global_Logistics_Management_System.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services
{
    /// <summary>
    /// Service layer for contract-related business operations.
    /// </summary>
    public interface IContractService
    {
        Task<List<Contract>> GetAllContractsAsync(CancellationToken cancellationToken = default);
        Task<Contract?> GetContractByIdAsync(int id, CancellationToken cancellationToken = default);
        Task CreateContractAsync(Contract contract, CancellationToken cancellationToken = default);
        Task UpdateContractAsync(Contract contract, CancellationToken cancellationToken = default);
        Task DeleteContractAsync(int id, CancellationToken cancellationToken = default);

        IQueryable<Contract> GetFilteredContracts(DateTime? startDate, DateTime? endDate, string? status);
    }
}

