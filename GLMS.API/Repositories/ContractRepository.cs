using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Repositories
{
    /// <summary>
    /// EF Core repository for Contract entities.
    /// </summary>
    public sealed class ContractRepository : IContractRepository
    {
        private readonly GLMSDbContext _context;

        public ContractRepository(GLMSDbContext context)
        {
            _context = context;
        }

        public IQueryable<Contract> QueryWithClient()
        {
            return _context.Contracts.Include(c => c.Client).AsQueryable();
        }

        public Task<Contract?> GetByIdWithClientAsync(int id, CancellationToken cancellationToken = default)
        {
            return _context.Contracts
                .Include(c => c.Client)
                .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        }

        public async Task AddAsync(Contract contract, CancellationToken cancellationToken = default)
        {
            _context.Contracts.Add(contract);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default)
        {
            _context.Contracts.Update(contract);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var contract = await _context.Contracts.FindAsync(new object[] { id }, cancellationToken);
            if (contract == null) return;

            _context.Contracts.Remove(contract);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<int>> ExpireEndedContractsAsync(DateTime today, CancellationToken cancellationToken = default)
        {
            var expiredContracts = await _context.Contracts
                .Where(c => c.EndDate < today && c.Status != "Expired")
                .ToListAsync(cancellationToken);

            if (!expiredContracts.Any()) return Array.Empty<int>();

            foreach (var contract in expiredContracts)
            {
                contract.Status = "Expired";
            }

            await _context.SaveChangesAsync(cancellationToken);
            return expiredContracts.Select(c => c.Id).ToList();
        }
    }
}

