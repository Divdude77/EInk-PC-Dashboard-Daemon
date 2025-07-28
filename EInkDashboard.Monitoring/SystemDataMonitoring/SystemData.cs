using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace EInkDashboard.Monitoring.SystemDataMonitoring
{
    public class HardwareData
    {
        [JsonProperty("name")]
        public string HardwareName { get; set; } = "--";

        [JsonProperty("temp")]
        public string Temperature { get; set; } = "--";

        [JsonProperty("usage")]
        public string UsagePercentage { get; set; } = "--";
    }

    public class SystemData
    {
        [JsonProperty("cpu")]
        public HardwareData CpuData { get; set; }

        [JsonProperty("gpu")]
        public HardwareData GpuData { get; set; }

        [JsonProperty("ram")]
        public HardwareData RamData { get; set; }

        public SystemData() {
            CpuData = new();
            GpuData = new();
            RamData = new();
        }
    }
}
