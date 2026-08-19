using Global_Logistics_Management_System.Models;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace Global_Logistics_Management_System.Repositories
{
    /// <summary>
    /// Repository abstraction for Client persistence and queries.
    /// </summary>
    public interface IClientRepository
    {
        IQueryable<Client> Query();
        Task<List<Client>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}

