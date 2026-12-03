using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.DigitalOcean.API.Models.Responses;
using LagoVista.Core.Validation;

namespace LagoVista.DigitalOcean.API
{
    public interface IDomainRecordsClient
    {
        /// <summary>
        /// Retrieve all records configured for a domain
        /// </summary>
        Task<InvokeResult<DomainRecordList>> GetAllAsync(string domainName);

        /// <summary>
        /// Create a new record for a domain.
        /// </summary>
        Task<InvokeResult<DomainRecordResult>> CreateAsync(string domainName, Models.Requests.DomainRecord record);

        /// <summary>
        /// Retrieve a specific domain record
        /// </summary>
        Task<InvokeResult<DomainRecordResult>> GetAsync(string domainName, int recordId);

        /// <summary>
        /// Delete a record for a domain
        /// </summary>
        Task<InvokeResult> DeleteAsync(string domainName, int recordId);

        /// <summary>
        /// Update an existing record for a domain
        /// </summary>
        Task<InvokeResult<DomainRecordResult>> UpdateAsync(string domainName, int recordId, Models.Requests.DomainRecord newRecord);
    }
}