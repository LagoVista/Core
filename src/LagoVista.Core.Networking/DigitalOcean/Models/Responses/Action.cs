using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace LagoVista.DigitalOcean.API.Models.Responses
{
    /// <summary>
    /// Actions are records of events that have occurred on the resources in your account. These can be things like rebooting a
    /// Droplet, or transferring an image to a new region.
    /// </summary>
    public class Action {
        /// <summary>
        /// A unique numeric ID that can be used to identify and reference an action.
        /// </summary>
        public Int64 Id { get; set; }

        /// <summary>
        /// The current status of the action. This can be "in-progress", "completed", or "errored".
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// This is the type of action that the object represents. For example, this could be "transfer" to represent the state of
        /// an image transfer action.
        /// </summary>
        public string Type { get; set; }

        /// <summary>
        /// A time value given in ISO8601 combined date and time format that represents when the action was initiated.
        /// </summary>
        [JsonProperty("started_at")]
        public string StartedAt { get; set; }

        /// <summary>
        /// A time value given in ISO8601 combined date and time format that represents when the action was completed.
        /// </summary>
        [JsonProperty("completed_at")]
        public string CompletedAt { get; set; }

        /// <summary>
        /// A unique identifier for the resource that the action is associated with.
        /// </summary>
        [JsonProperty("resource_id")]
        public Int64? ResourceId { get; set; }

        /// <summary>
        /// The type of resource that the action is associated with.
        /// </summary>
        [JsonProperty("resource_type")]
        public string ResourceType { get; set; }

        /// <summary>
        /// Embedded region object
        /// </summary>
        public Region Region { get; set; }

        /// <summary>
        /// A slug representing the region where the action occurred.
        /// </summary>
        [JsonProperty("resource_slug")]
        public string RegionSlug { get; set; }
    }

    public class ActionResult
    {
        [JsonProperty("action")]
        public Action Action { get; set; }
    }

    public class ActionsResult
    {
        [JsonProperty("links")]
        public ActionResults Links { get; set; }
    }

    public class ActionList
    {
        public List<Action> Actions { get; set; }
    }

    public class ActionResults
    {
        [JsonProperty("actions")]
        public List<Link> Links { get; set; }
    }

    public class Link
    {
        [JsonProperty("id")]
        public Int64 Id { get; set; }

        [JsonProperty("rel")]
        public string Rel { get; set; }

        [JsonProperty("href")]
        public string HRef { get; set; }
    }

}