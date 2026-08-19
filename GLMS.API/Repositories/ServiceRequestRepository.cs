using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Repositories
{
    /// <summary>
    /// EF Core repository for ServiceRequest entities.
    /// </summary>
    public sealed class ServiceRequestRepository : IServiceRequestRepository
    {
        private readonly GLMSDbContext _context;

        public ServiceRequestRepository(GLMSDbContext context)
        {
            _context = context;
        }

        public IQueryable<ServiceRequest> QueryWithContractAndClient()
        {
            return _context.ServiceRequests
                .Include(sr => sr.Contract)
                .ThenInclude(c => c!.Client);
        }

        public async Task AddAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken = default)
        {
            _context.ServiceRequests.Add(serviceRequest);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}

