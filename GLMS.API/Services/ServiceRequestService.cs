using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Repositories;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Global_Logistics_Management_System.Services
{
    /// <summary>
    /// Service layer for service-request business rules (validation, currency conversion).
    /// </summary>
    public class ServiceRequestService : IServiceRequestService
    {
        private readonly IServiceRequestRepository _requests;
        private readonly IContractRepository _contracts;
        private readonly CurrencyService _currencyService;

        /// <summary>
        /// Creates the service-request service.
        /// </summary>
        /// <remarks>
        /// Service layer enforces business rules; repositories handle persistence and includes.
        /// </remarks>
        public ServiceRequestService(IServiceRequestRepository requests, IContractRepository contracts, CurrencyService currencyService)
        {
            _requests = requests;
            _contracts = contracts;
            _currencyService = currencyService;
        }

        /// <summary>
        /// Returns all requests including their Contract and Client (prevents N+1 in views).
        /// </summary>
        public Task<List<ServiceRequest>> GetAllRequestsAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            return _requests.QueryWithContractAndClient().ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Creates a new request after validating the parent contract and calculating ZAR cost.
        /// </summary>
        public async Task CreateServiceRequestAsync(ServiceRequest serviceRequest, System.Threading.CancellationToken cancellationToken = default)
        {
            var contract = await _contracts.GetByIdWithClientAsync(serviceRequest.ContractId, cancellationToken);
            if (contract == null)
                throw new Exception("Contract not found.");

            if (contract.Status == "Expired" || contract.Status == "OnHold")
            {
                throw new InvalidOperationException("Cannot create service request. Associated contract is Expired or OnHold.");
            }

            serviceRequest.CostZAR = await _currencyService.GetZarCostAsync(serviceRequest.CostUSD);

            await _requests.AddAsync(serviceRequest, cancellationToken);
        }
    }
}
