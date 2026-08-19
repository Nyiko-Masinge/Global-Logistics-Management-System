using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GLMS.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ServiceRequestsApiController : ControllerBase
    {
        private readonly IServiceRequestService _serviceRequestService;
        private readonly GLMSDbContext _context;

        public ServiceRequestsApiController(IServiceRequestService serviceRequestService, GLMSDbContext context)
        {
            _serviceRequestService = serviceRequestService;
            _context = context;
        }

        // GET: api/ServiceRequestsApi
        [HttpGet]
        public async Task<IActionResult> GetServiceRequests()
        {
            var isClient = User.IsInRole("Client");
            var clientIdClaim = User.FindFirst("ClientId")?.Value;

            var requests = await _context.ServiceRequests
                .Include(s => s.Contract)
                .ThenInclude(c => c!.Client)
                .ToListAsync();

            if (isClient && !string.IsNullOrEmpty(clientIdClaim) && int.TryParse(clientIdClaim, out var clientId))
            {
                requests = requests.Where(sr => sr.Contract != null && sr.Contract.ClientId == clientId).ToList();
            }

            return Ok(requests);
        }

        // GET: api/ServiceRequestsApi/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetServiceRequest(int id)
        {
            var request = await _context.ServiceRequests
                .Include(s => s.Contract)
                .ThenInclude(c => c!.Client)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (request == null) return NotFound();

            var isClient = User.IsInRole("Client");
            var clientIdClaim = User.FindFirst("ClientId")?.Value;

            if (isClient && !string.IsNullOrEmpty(clientIdClaim) && int.TryParse(clientIdClaim, out var clientId))
            {
                if (request.Contract == null || request.Contract.ClientId != clientId)
                {
                    return Forbid();
                }
            }

            return Ok(request);
        }

        // POST: api/ServiceRequestsApi
        [HttpPost]
        public async Task<IActionResult> CreateServiceRequest([FromBody] ServiceRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var contract = await _context.Contracts.FindAsync(request.ContractId);
            if (contract == null) return BadRequest("Contract not found");

            var isClient = User.IsInRole("Client");
            var clientIdClaim = User.FindFirst("ClientId")?.Value;

            if (isClient && !string.IsNullOrEmpty(clientIdClaim) && int.TryParse(clientIdClaim, out var clientId))
            {
                if (contract.ClientId != clientId) return Forbid();
            }

            try
            {
                await _serviceRequestService.CreateServiceRequestAsync(request);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }

            return CreatedAtAction(nameof(GetServiceRequest), new { id = request.Id }, request);
        }

        // PUT: api/ServiceRequestsApi/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateServiceRequest(int id, [FromBody] ServiceRequest request)
        {
            if (id != request.Id) return BadRequest();
            if (!ModelState.IsValid) return BadRequest(ModelState);

            _context.Entry(request).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await ServiceRequestExists(id)) return NotFound();
                throw;
            }

            return NoContent();
        }

        // DELETE: api/ServiceRequestsApi/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteServiceRequest(int id)
        {
            var request = await _context.ServiceRequests.FindAsync(id);
            if (request == null) return NotFound();

            _context.ServiceRequests.Remove(request);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private Task<bool> ServiceRequestExists(int id)
        {
            return _context.ServiceRequests.AnyAsync(e => e.Id == id);
        }
    }
}
