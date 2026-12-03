using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.DigitalOcean.API.Models.Responses;
using LagoVista.Core.Validation;

namespace LagoVista.DigitalOcean.API {
    public interface ISizesClient {
        /// <summary>
        /// Retrieve all DigitalOcean Droplet Sizes
        /// </summary>
        Task<InvokeResult<SizeList>> GetAllAsync();
    }
}