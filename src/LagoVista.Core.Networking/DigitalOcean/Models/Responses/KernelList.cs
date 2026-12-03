using System;
using System.Collections.Generic;
using System.Text;

namespace LagoVista.DigitalOcean.API.Models.Responses
{
    public class KernelList
    {
        public IList<Kernel> Kernels { get; set; }
    }
}
