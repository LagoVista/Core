using System.Collections.Generic;
using System.Threading.Tasks;
using LagoVista.DigitalOcean.API.Models.Responses;
using LagoVista.Core.Validation;
using System;

namespace LagoVista.DigitalOcean.API
{
    public interface IActionsClient
    {
        /// <summary>
        /// Retrieve all actions that have been executed on the current account (note plural on actions)
        /// </summary>
        Task<InvokeResult<ActionsResult>> GetAllAsync();

        /// <summary>
        /// Retrieve an existing action (note singular on action)
        /// </summary>
        Task<InvokeResult<ActionResult>> GetAsync(Int64 actionId);
    }
}