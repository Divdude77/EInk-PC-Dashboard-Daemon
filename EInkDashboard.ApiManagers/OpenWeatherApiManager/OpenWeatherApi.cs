using EInkDashboard.ApiManagers.HttpUtil;
using Newtonsoft.Json;
using EInkDashboard.SecretsAccess;

namespace EInkDashboard.ApiManagers.OpenWeatherApiManager
{
    public static class OpenWeatherApi
    {
        private const string _ipGeolocationBaseUri = "https://api.ipgeolocation.io/v2/ipgeo?";
        private static readonly string _ipGeolocationApiKey = Secrets.GetIpGeolocationApiKey();

        private const string _openWeatherOneCallBaseUri = "https://api.openweathermap.org/data/3.0/onecall?";
        private static readonly string _openWeatherOneCallApiKey = Secrets.GetOpenWeatherOneCallApiKey();

        public static async Task<IPGeolocationLocationData> GetIPGeolocationData()
        {
            HttpClient httpClient = SharedHttpClient.GetClient();
            HttpResponseMessage response = await httpClient.GetAsync(_ipGeolocationBaseUri + $"apiKey={_ipGeolocationApiKey}");
            response.EnsureSuccessStatusCode();
            string responseStr = await response.Content.ReadAsStringAsync();

            return (JsonConvert.DeserializeObject<IPGeolocationData>(responseStr) 
                ?? throw new InvalidDataException("Deserialized object is null")).Location;
        }

        public static async Task<OpenWeatherData> GetHourlyWeatherdata(float lat, float lon) {
            HttpClient httpClient = SharedHttpClient.GetClient();
            HttpResponseMessage response = await httpClient.GetAsync(_openWeatherOneCallBaseUri +
                                                                     $"lat={lat}&lon={lon}&" +
                                                                     $"exlcude=current,minutely,alerts&" +
                                                                     $"units=metric&" +
                                                                     $"apiKey={_openWeatherOneCallApiKey}");

            response.EnsureSuccessStatusCode();
            string responseStr = await response.Content.ReadAsStringAsync();

            return (JsonConvert.DeserializeObject<OpenWeatherData>(responseStr)
                ?? throw new InvalidDataException("Deserialized object is null"));
        }
    }
}
