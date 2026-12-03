using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.DigitalOcean.API.Models.Responses;
using LagoVista.Core.Validation;

namespace LagoVista.DigitalOcean.API
{
    public interface IDomainsClient
    {
        /// <summary>
        /// Retrieve a list of all domains in your account
        /// </summary>
        Task<InvokeResult<DomainList>> GetAllAsync();

        /// <summary>
        /// Create a new domain
        /// </summary>
        Task<InvokeResult<Domain>> CreateAsync(Models.Requests.Domain domain);

        /// <summary>
        /// Retrieve a specific domain
        /// </summary>
        Task<InvokeResult<Domain>> GetAsync(string domainName);

        /// <summary>
        /// Delete an existing domain
        /// </summary>
        Task<InvokeResult> DeleteAsync(string domainName);
    }
}