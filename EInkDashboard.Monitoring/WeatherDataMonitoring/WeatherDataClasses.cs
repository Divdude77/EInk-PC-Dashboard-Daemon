using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EInkDashboard.Monitoring.WeatherDataMonitoring
{
    public class WeatherData
    {
        [JsonProperty("location")]
        public string Location { get; set; } = "--";
        [JsonProperty("temp")]
        public string Temperature { get; set; } = "--";
        [JsonProperty("rainProb")]
        public string RainProbability { get; set; } = "--";
        [JsonProperty("uvi")]
        public string UvIndex { get; set; } = "--";
        [JsonProperty("icon")]
        public string Icon { get; set; } = "--";

    }
}
