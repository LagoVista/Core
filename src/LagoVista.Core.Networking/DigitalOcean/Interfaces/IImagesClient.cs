using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.Core.Validation;
using LagoVista.DigitalOcean.API.Models.Requests;
using LagoVista.DigitalOcean.API.Models.Responses;

namespace LagoVista.DigitalOcean.API
{
    public interface IImagesClient
    {
        Task<InvokeResult> DeleteAsync(int imageId);
        Task<InvokeResult<Models.Responses.ImageList>> GetAllAsync(ImageType type = ImageType.All);
        Task<InvokeResult<Models.Responses.Image>> GetAsync(object imageIdOrSlug);
        Task<InvokeResult<Models.Responses.Image>> Update(int imageId, Models.Requests.Image image);
    }
}