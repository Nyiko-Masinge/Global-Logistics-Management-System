using Global_Logistics_Management_System.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services
{
    /// <summary>
    /// Service layer for service-request related business operations.
    /// </summary>
    public interface IServiceRequestService
    {
        Task<List<ServiceRequest>> GetAllRequestsAsync(CancellationToken cancellationToken = default);
        Task CreateServiceRequestAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken = default);
    }
}

