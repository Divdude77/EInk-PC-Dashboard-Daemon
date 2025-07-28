using Newtonsoft.Json;

namespace EInkDashboard.Monitoring.SpotifyDataMonitoring
{
    public class SpotifyData
    {
        [JsonProperty("name")]
        public string Name { get; set; } = "--";
        [JsonProperty("artists")]
        public string Artists { get; set; } = "--";
        [JsonProperty("image")]
        public string Image { get; set; } = "--";
        // Add image
    }
}
