using Global_Logistics_Management_System.Models;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Repositories
{
    /// <summary>
    /// Repository abstraction for ServiceRequest persistence and queries.
    /// </summary>
    public interface IServiceRequestRepository
    {
        /// <summary>
        /// Returns a base query including Contract and Client.
        /// </summary>
        IQueryable<ServiceRequest> QueryWithContractAndClient();

        /// <summary>
        /// Persists a new service request.
        /// </summary>
        Task AddAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken = default);
    }
}

