using System;
using System.Collections.Generic;
using System.Text;

namespace LagoVista.DigitalOcean.API.Models.Responses
{
    public class DOListResponse<TListResponseModel>
    {
        public IReadOnlyList<TListResponseModel> ListItems { get; set; }
    }
}
