using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EInkDashboard.ApiManagers.OpenWeatherApiManager
{
    public class IPGeolocationData
    {
        [JsonProperty("location")]
        public IPGeolocationLocationData Location { get; set; }
    }

    public class IPGeolocationLocationData
    {
        [JsonProperty("district")]
        public string District { get; set; }

        [JsonProperty("latitude")]
        public float Latitude { get; set; }

        [JsonProperty("longitude")]
        public float Longitude { get; set; }
    }

    public class OpenWeatherData
    {
        [JsonProperty("lat")]
        public float Latitude { get; set; }

        [JsonProperty("lon")]
        public float Longitude { get; set; }

        [JsonProperty("hourly")]
        public List<HourlyOpenWeatherData> HourlyOpenWeatherData { get; set; }

        [JsonProperty("daily")]
        public List<DailyOpenWeatherData> DailyOpenWeatherData { get; set; }
    }

    public class HourlyOpenWeatherData
    {
        [JsonProperty("dt")]
        public int Time { get; set; }

        [JsonProperty("temp")]
        public float Temperature { get; set; }

        [JsonProperty("uvi")]
        public float UvIndex { get; set; }

        [JsonProperty("pop")]
        public float RainProbability { get; set; }

        [JsonProperty("weather")]
        public List<WeatherConditionData> WeatherConditionData { get; set; }
    }

    public class WeatherConditionData {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("main")]
        public string Main { get; set; }

        [JsonProperty("icon")]
        public string Icon { get; set; }
    }

    public class DailyOpenWeatherData
    {
        [JsonProperty("moon_phase")]
        public float MoonPhase { get; set; }
    }
}
