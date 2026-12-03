using System.Threading.Tasks;
using LagoVista.DigitalOcean.API.Models.Responses;
using LagoVista.Core.Validation;

namespace LagoVista.DigitalOcean.API {
    public interface IImageActionsClient {
        /// <summary>
        /// Transfer an Image to another region
        /// </summary>
        Task<InvokeResult<Action>> TransferAsync(int imageId, string regionSlug);

        /// <summary>
        /// Retrieve an existing Image Action
        /// </summary>
        Task<InvokeResult<Action>> GetActionAsync(int imageId, int actionId);
    }
}