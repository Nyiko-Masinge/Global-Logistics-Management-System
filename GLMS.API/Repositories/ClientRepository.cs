using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Repositories
{
    /// <summary>
    /// EF Core repository for Client entities.
    /// </summary>
    public sealed class ClientRepository : IClientRepository
    {
        private readonly GLMSDbContext _context;

        public ClientRepository(GLMSDbContext context)
        {
            _context = context;
        }

        public IQueryable<Client> Query() => _context.Clients.AsQueryable();

        public Task<List<Client>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return _context.Clients.ToListAsync(cancellationToken);
        }
    }
}

