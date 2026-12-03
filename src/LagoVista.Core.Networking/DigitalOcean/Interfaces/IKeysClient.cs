using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.Core.Validation;
using LagoVista.DigitalOcean.API.Models.Requests;
using LagoVista.DigitalOcean.API.Models.Responses;

namespace LagoVista.DigitalOcean.API
{
    public interface IKeysClient
    {
        Task<InvokeResult<Models.Responses.Key>> CreateAsync(Models.Requests.Key key);
        Task<InvokeResult> DeleteAsync(string keyIdOrFingerprint);
        Task<InvokeResult<Models.Responses.KeyList>> GetAllAsync();
        Task<InvokeResult<Models.Responses.Key>> GetAsync(string keyIdOrFingerprint);
        Task<InvokeResult<Models.Responses.Key>> UpdateAsync(string keyIdOrFingerprint, Models.Requests.Key key);
    }
}