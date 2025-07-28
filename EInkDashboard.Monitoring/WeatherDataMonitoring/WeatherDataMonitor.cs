using EInkDashboard.ApiManagers.OpenWeatherApiManager;
using System.Text.Json;

namespace EInkDashboard.Monitoring.WeatherDataMonitoring
{
    public class WeatherDataMonitor : MonitorBase<WeatherData>
    {
        private Tuple<float, float>? _location;

        private DateTime? _lastData;

        public WeatherDataMonitor(WeatherData weatherData, object weatherDataLock, CancellationToken cancellationToken) : base(weatherData, weatherDataLock, cancellationToken) { }

        public override void BeginMonitoring()
        {
            Console.WriteLine("Monitoring weather...");
            _monitorTask = Task.Run(() => MonitorWeatherData(), _ct);
        }

        private async Task MonitorWeatherData()
        {
            while (!_ct.IsCancellationRequested)
            {
                if (_location is null)
                {
                    try
                    {
                        IPGeolocationLocationData geolocationData = await OpenWeatherApi.GetIPGeolocationData();
                        _location = new(geolocationData.Latitude, geolocationData.Longitude);
                        lock (_lock)
                        {
                            _data.Location = geolocationData.District;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Failed to get geolocation data: {ex.Message}");
                        continue;
                    }

                }
                
                if (_lastData != null && (DateTime.Now - _lastData.Value).TotalMinutes < 60) continue;

                OpenWeatherData weatherData = await OpenWeatherApi.GetHourlyWeatherdata(_location!.Item1, _location!.Item2);

                lock (_lock)
                {
                    try
                    {
                        HourlyOpenWeatherData hourForecast = weatherData.HourlyOpenWeatherData[0];
                        DailyOpenWeatherData dailyForecast = weatherData.DailyOpenWeatherData[0];

                        _data.Temperature = ((int)hourForecast.Temperature).ToString();
                        _data.RainProbability = ((int)(hourForecast.RainProbability * 100)).ToString();
                        _data.UvIndex = ((int)hourForecast.UvIndex).ToString();
                        _data.Icon = GetWeatherIcon(hourForecast.WeatherConditionData[0].Id, hourForecast.WeatherConditionData[0].Icon, dailyForecast.MoonPhase);
                    }
                    catch
                    {
                        // Rest values and go to next iteration, OpenWeather didn't give us the correct value
                        _data.Temperature = "--";
                        _data.RainProbability = "--";
                        _data.UvIndex = "--";
                        _data.Icon = "--";
                    }
                }
                    
                _lastData = DateTime.Now;
            }
        }

        public string GetWeatherIcon(int id, string icon, float moonPhase)
        {
            if (200 <= id && id <= 202) return "thunderstorm";
            if (210 <= id && id <= 221) return "lightning";
            if (230 <= id && id <= 232) return "storm-showers";

            if (300 <= id && id <= 310 || id == 321) return "showers";
            if (311 <= id && id <= 314) return "rain-mix";

            if (id == 500 || id == 520) return "showers";
            if (501 <= id && id <= 504 || id == 521 ||
                id == 522 || id == 531) return "rain";
            if (id == 511) return "snowflake";

            if (id == 600 || id == 621) return "snow";
            if (id == 601 || id == 602 || id == 622) return "snow-wind";
            if (611 <= id && id <= 620) return "sleet";

            if (id == 701 || id == 721 || id == 741 || id == 771) return "fog";
            if (id == 711 || id == 762) return "smoke";
            if (id == 731 || id == 751 || id == 761) return "dust";
            if (id == 781) return "tornado";

            if (id == 800)
            {
                if (icon == "01d") return "clear";
                if (icon == "01n")
                {
                    if (moonPhase == 0 || moonPhase == 1) return "new-moon";

                    if (moonPhase < 0.25)
                    {
                        int waxingPhase = (int)Math.Ceiling(1 + (moonPhase / 0.25) * 5);
                        return $"waxing-crescent-moon-{waxingPhase}";
                    }

                    if (moonPhase == 0.25) return "first-quarter-moon";

                    if (moonPhase < 0.5)
                    {
                        int waxingPhase = (int)Math.Ceiling(1 + ((moonPhase - 0.25) / 0.25) * 5);
                        return $"waxing-gibbous-moon-{waxingPhase}";
                    }

                    if (moonPhase == 0.5) return "full-moon";

                    if (moonPhase < 0.75)
                    {
                        int waningPhase = (int)Math.Ceiling(1 + ((moonPhase - 0.5) / 0.25) * 5);
                        return $"waning-gibbous-moon-{waningPhase}";
                    }

                    if (moonPhase == 0.75) return "last-quarter-moon";

                    if (moonPhase < 1)
                    {
                        int waningPhase = (int)Math.Ceiling(1 + ((moonPhase - 0.75) / 0.25) * 5);
                        return $"waning-crescent-moon-{waningPhase}";
                    }
                }
            }

            if (id == 801)
            {
                if (icon == "02d") return "day-cloudy";
                if (icon == "02n") return "night-cloudy";
            }
            if (id == 802) return "cloud";
            if (id == 803 || id == 804) return "cloudy";

            throw new ArgumentException("Invalid Weather Provided!");
        }

        public override void Dispose()
        {
            _monitorTask?.Wait();
        }
    }
}
