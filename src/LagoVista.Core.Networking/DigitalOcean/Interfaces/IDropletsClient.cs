using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.Core.Validation;
using LagoVista.DigitalOcean.API.Models.Requests;
using LagoVista.DigitalOcean.API.Models.Responses;

namespace LagoVista.DigitalOcean.API
{
    public interface IDropletsClient
    {
        Task<InvokeResult<Models.Responses.DropletResult>> CreateAsync(Models.Requests.Droplet droplet);
        Task<InvokeResult> DeleteAsync(int dropletId);
        Task<InvokeResult> DeleteByTagAsync(string tagName);
        Task<InvokeResult<Models.Responses.ActionList>> GetActionsAsync(int dropletId);
        Task<InvokeResult<Models.Responses.DropletList>> GetAllAsync();
        Task<InvokeResult<Models.Responses.DropletList>> GetAllByTagAsync(string tagName);
        Task<InvokeResult<Models.Responses.DropletResult>> GetAsync(int dropletId);
        Task<InvokeResult<Models.Responses.ImageList>> GetBackupsAsync(int dropletId);
        Task<InvokeResult<KernelList>> GetKernelsAsync(int dropletId);
        Task<InvokeResult<Models.Responses.ImageList>> GetSnapshotsAsync(int dropletId);
        Task<InvokeResult<DropletUpgradeList>> GetUpgradesAsync();
    }
}