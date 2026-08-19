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
    public class ContractsApiController : ControllerBase
    {
        private readonly IContractService _contractService;

        public ContractsApiController(IContractService contractService)
        {
            _contractService = contractService;
        }

        // GET: api/ContractsApi
        [HttpGet]
        public async Task<IActionResult> GetContracts([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, [FromQuery] string? status, [FromQuery] int? page, [FromQuery] int? pageSize)
        {
            var isClient = User.IsInRole("Client");
            var clientIdClaim = User.FindFirst("ClientId")?.Value;

            var contractsQuery = _contractService.GetFilteredContracts(startDate, endDate, status);

            if (isClient && !string.IsNullOrEmpty(clientIdClaim) && int.TryParse(clientIdClaim, out var clientId))
            {
                contractsQuery = contractsQuery.Where(c => c.ClientId == clientId);
            }

            // If pagination parameters are provided, return paged result
            if (page.HasValue && pageSize.HasValue && page.Value > 0 && pageSize.Value > 0)
            {
                var total = await contractsQuery.CountAsync();
                var skip = (page.Value - 1) * pageSize.Value;
                var items = await contractsQuery.Skip(skip).Take(pageSize.Value).ToListAsync();

                var paged = new PagedResult<Contract>
                {
                    Items = items,
                    TotalCount = total,
                    Page = page.Value,
                    PageSize = pageSize.Value
                };

                return Ok(paged);
            }

            var contracts = await contractsQuery.ToListAsync();
            return Ok(contracts);
        }

        // GET: api/ContractsApi/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetContract(int id)
        {
            var contract = await _contractService.GetContractByIdAsync(id);
            if (contract == null) return NotFound();

            var isClient = User.IsInRole("Client");
            var clientIdClaim = User.FindFirst("ClientId")?.Value;

            if (isClient && !string.IsNullOrEmpty(clientIdClaim) && int.TryParse(clientIdClaim, out var clientId))
            {
                if (contract.ClientId != clientId) return Forbid();
            }

            return Ok(contract);
        }

        // POST: api/ContractsApi
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateContract([FromBody] Contract contract)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            await _contractService.CreateContractAsync(contract);
            return CreatedAtAction(nameof(GetContract), new { id = contract.Id }, contract);
        }

        // PUT: api/ContractsApi/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateContract(int id, [FromBody] Contract contract)
        {
            if (id != contract.Id) return BadRequest();
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                await _contractService.UpdateContractAsync(contract);
            }
            catch (DbUpdateConcurrencyException)
            {
                var existing = await _contractService.GetContractByIdAsync(id);
                if (existing == null) return NotFound();
                throw;
            }

            return NoContent();
        }

        // PATCH: api/ContractsApi/5/status
        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PatchStatus(int id, [FromBody] string status)
        {
            var contract = await _contractService.GetContractByIdAsync(id);
            if (contract == null) return NotFound();

            contract.Status = status;
            await _contractService.UpdateContractAsync(contract);

            return Ok(new { message = $"Contract status successfully updated to {status}" });
        }

        // DELETE: api/ContractsApi/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteContract(int id)
        {
            var contract = await _contractService.GetContractByIdAsync(id);
            if (contract == null) return NotFound();

            await _contractService.DeleteContractAsync(id);
            return NoContent();
        }
    }
}
