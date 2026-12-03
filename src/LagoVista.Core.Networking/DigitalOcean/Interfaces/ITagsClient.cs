using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.Core.Validation;
using LagoVista.DigitalOcean.API.Models.Responses;

namespace LagoVista.DigitalOcean.API
{
    public interface ITagsClient
    {
        Task<InvokeResult<Tag>> CreateAsync(string tagName);
        Task<InvokeResult> DeleteAsync(string tagName);
        Task<InvokeResult<TagList>> GetAllAsync();
        Task<InvokeResult<Tag>> GetAsync(string tagName);
        Task<InvokeResult<Tag>> TagAsync(string tagName, List<KeyValuePair<string, string>> resources);
        Task<InvokeResult> UntagAsync(string tagName, List<KeyValuePair<string, string>> resources);
    }
}