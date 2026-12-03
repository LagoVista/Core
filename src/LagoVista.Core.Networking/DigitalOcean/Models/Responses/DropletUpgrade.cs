using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace LagoVista.DigitalOcean.API.Models.Responses
{
    public class DropletUpgrade {
        /// <summary>
        /// The affected droplet's ID
        /// </summary>
        [JsonProperty("droplet_id")]
        public int DropletId { get; set; }

        /// <summary>
        /// A time value given in ISO8601 combined date and time format that represents when the migration will occur for the droplet.
        /// </summary>
        [JsonProperty("date_of_migration")]
        public string DateOfMigration { get; set; }

        /// <summary>
        /// A URL pointing to the Droplet's API endpoint. This is the endpoint to be used if you want to retrieve information about the droplet.
        /// </summary>
        public string Url { get; set; }
    }

    public class DropletUpgradeList
    {
        [JsonProperty("droplet_upgrades")]
        public List<DropletUpgrade> DropletUpgrades { get; set; }
    }
}

