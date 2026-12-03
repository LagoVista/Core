using System;
using System.Collections.Generic;
using System.Text;

namespace LagoVista.DigitalOcean.API
{
    public interface IDigitalOceanSettings
    {
        string DigitalOceanAPIToken { get; set; }
    }
}
