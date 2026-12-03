using System.Threading.Tasks;
using LagoVista.Core.Validation;
using LagoVista.DigitalOcean.API.Models.Responses;

namespace LagoVista.DigitalOcean.API
{
    public interface IDropletActionsClient
    {
        Task<InvokeResult<Action>> ChangeKernelAsync(int dropletId, int kernelId);
        Task<InvokeResult<Action>> DisableBackupsAsync(int dropletId);
        Task<InvokeResult<Action>> EnableIpv6Async(int dropletId);
        Task<InvokeResult<Action>> EnablePrivateNetworkingAsync(int dropletId);
        Task<InvokeResult<Action>> GetDropletActionAsync(int dropletId, int actionId);
        Task<InvokeResult<Action>> PowerCycleAsync(int dropletId);
        Task<InvokeResult<Action>> PowerOffAsync(int dropletId);
        Task<InvokeResult<Action>> PowerOnAsync(int dropletId);
        Task<InvokeResult<Action>> RebootAsync(int dropletId);
        Task<InvokeResult<Action>> RebuildAsync(int dropletId, object imageIdOrSlug);
        Task<InvokeResult<Action>> RenameAsync(int dropletId, string name);
        Task<InvokeResult<Action>> ResetPasswordAsync(int dropletId);
        Task<InvokeResult<Action>> ResizeAsync(int dropletId, string sizeSlug);
        Task<InvokeResult<Action>> RestoreAsync(int dropletId, int imageId);
        Task<InvokeResult<Action>> ShutdownAsync(int dropletId);
        Task<InvokeResult<Action>> SnapshotAsync(int dropletId, string name);
    }
}