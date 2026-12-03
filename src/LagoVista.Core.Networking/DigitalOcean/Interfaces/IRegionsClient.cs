using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.DigitalOcean.API.Models.Responses;
using LagoVista.Core.Validation;

namespace LagoVista.DigitalOcean.API {
    public interface IRegionsClient {
        /// <summary>
        /// Retrieve all DigitalOcean regions
        /// </summary>
        Task<InvokeResult<RegionList>> GetAllAsync();
    }
}