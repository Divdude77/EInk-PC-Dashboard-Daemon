using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Text;
using System.Threading.Tasks;

using EInkDashboard.Monitoring.GameDataMonitoring;
using EInkDashboard.Monitoring.SpotifyDataMonitoring;
using EInkDashboard.Monitoring.SystemDataMonitoring;
using EInkDashboard.Monitoring.WeatherDataMonitoring;

namespace EInkDashboardDaemon.Aggregator
{
    [SupportedOSPlatform("windows")]
    internal class AggregatedData(WeatherData weatherData, SystemData systemData, GameData gameData, SpotifyData spotifyData)
    {
        [JsonProperty("dateTimeData")]
        public DateTimeData DateTimeData { get; set; } = new();
        [JsonProperty("weatherData")]
        public WeatherData WeatherData { get; set; } = weatherData;
        [JsonProperty("systemData")]
        public SystemData SystemData { get; set; } = systemData;
        [JsonProperty("gameData")]
        public GameData GameData { get; set; } = gameData;
        [JsonProperty("spotifyData")]
        public SpotifyData SpotifyData { get; set; } = spotifyData;
    }

    internal class DateTimeData()
    {
        [JsonProperty("timeHH")]
        public static string TimeHH => DateTime.Now.ToString("HH");
        [JsonProperty("timeMM")]
        public static string TimeMM => DateTime.Now.ToString("mm");
        [JsonProperty("date")]
        public static string Date => DateTime.Now.ToString("dd MMMM yyyy");
    }
}