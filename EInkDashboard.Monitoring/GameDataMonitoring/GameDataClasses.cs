using Newtonsoft.Json;

namespace EInkDashboard.Monitoring.GameDataMonitoring
{
    public class GameData
    {
        private DateTime? _startTime { get; set; } = null;

        private List<float> _fpsSamples { get; set; } = new();

        [JsonProperty("name")]
        public string GameName { get; set; } = "--";

        [JsonProperty("timeElapsed")]
        public string TimeElapsed
        {
            get
            {
               
                    if (_startTime == null) return "--";
                    TimeSpan elapsed = DateTime.Now - _startTime.Value;

                    if (elapsed.Hours > 0)
                        return $"{elapsed.Hours}h {elapsed.Minutes}m";
                    return $"{elapsed.Minutes}m";

            }
        }

        [JsonProperty("fpsAvg")]
        public string FpsAverage
        {
            get
            {
                if (_fpsSamples.Count == 0) return "--";

                float avg = _fpsSamples.Average();
                if (float.IsNaN(avg) || float.IsInfinity(avg)) return "--";

                return ((int)avg).ToString();
            }
        }

        [JsonProperty("fpsMax")]
        public string FpsMax
        {
            get
            {
                if (_fpsSamples.Count == 0) return "--";

                float max = _fpsSamples.Max();
                if (float.IsNaN(max) || float.IsInfinity(max)) return "--";

                return ((int)max).ToString();
            }
        }

        [JsonProperty("fpsMin")]
        public string FpsMin
        {
            get
            {
                if (_fpsSamples.Count == 0) return "--";

                float min = _fpsSamples.Min();
                if (float.IsNaN(min) || float.IsInfinity(min)) return "--";

                return ((int)min).ToString();
            }
        }

        public void AddFps(float fps)
        {
            _fpsSamples.Add(fps);
            // Keep only last 180 FPS values
            if (_fpsSamples.Count > 180) _fpsSamples.RemoveAt(0);
        }

        public void SetStartTime(DateTime startTime)
        {
            if (_startTime != null) return; // Already set
            _startTime = startTime;
        }

        public void Clear()
        {
            _startTime = null;
            _fpsSamples.Clear();
            GameName = "--";
        }
    }
}
