using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LibreHardwareMonitor.Hardware;

namespace EInkDashboard.Monitoring.SystemDataMonitoring
{
    public class SystemDataMonitor : MonitorBase<SystemData>
    {
        private readonly Computer _computer = new()
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true
        };

        public SystemDataMonitor(SystemData systemData, object systemDataLock, CancellationToken cancellationToken) : base(systemData, systemDataLock, cancellationToken){
            _computer.Open();
        }

        public override void BeginMonitoring()
        {
            Console.WriteLine("Monitoring hardware...");
            _monitorTask = Task.Run(() => MonitorSystem(), _ct);
        }

        private void MonitorSystem()
        {
            while (!_ct.IsCancellationRequested)
            {
                lock (_lock)
                {
                    _computer.Accept(new UpdateVisitor());
                    foreach (IHardware hardware in _computer.Hardware)
                    {
                        HardwareData subData;

                        switch (hardware.HardwareType)
                        {
                            case HardwareType.Cpu:
                                subData = _data.CpuData;
                                break;
                            case HardwareType.GpuNvidia:
                            case HardwareType.GpuAmd:
                            case HardwareType.GpuIntel:
                                subData = _data.GpuData;
                                break;
                            case HardwareType.Memory:
                                subData = _data.RamData;
                                break;
                            default:
                                continue; // Skip other hardware types
                        }

                        subData.HardwareName = ShortenHardwareName(hardware.Name);

                        foreach (ISensor sensor in hardware.Sensors)
                        {
                            if (sensor.SensorType == SensorType.Temperature)
                            {
                                if (hardware.HardwareType == HardwareType.Cpu && sensor.Name != "Core Average") continue;
                                if ((hardware.HardwareType == HardwareType.GpuNvidia || hardware.HardwareType == HardwareType.GpuAmd || hardware.HardwareType == HardwareType.GpuIntel)
                                        && sensor.Name != "GPU Core") continue;
                                if (hardware.HardwareType == HardwareType.Memory && sensor.Name != "Memory") continue; // We don't know sensor name for RAM temperature yet.

                                subData.Temperature = sensor.Value.HasValue ? sensor.Value.Value.ToString("F0") : "--";
                            }

                            else if (sensor.SensorType == SensorType.Load)
                            {
                                if (hardware.HardwareType == HardwareType.Cpu && sensor.Name != "CPU Total") continue;
                                if ((hardware.HardwareType == HardwareType.GpuNvidia || hardware.HardwareType == HardwareType.GpuAmd || hardware.HardwareType == HardwareType.GpuIntel)
                                        && sensor.Name != "GPU Core") continue;
                                if (hardware.HardwareType == HardwareType.Memory && sensor.Name != "Memory") continue;

                                subData.UsagePercentage = sensor.Value.HasValue ? sensor.Value.Value.ToString("F0") : "--";
                            }
                        }
                    }
                }

                Task.Delay(1000, _ct).Wait();
            }
        }

        private static string ShortenHardwareName(string hardwareName)
        {
            List<string> omitWords = ["Core", "Processor", "Gen", "Generation", "Card", "GeForce"];
            var filteredWords = hardwareName.Split()
                .Where(w =>
                    !omitWords.Contains(w, StringComparer.OrdinalIgnoreCase) &&
                    !Regex.IsMatch(w, @"^\d+(st|nd|rd|th)$"));

            return string.Join(" ", filteredWords);
        }

        public override void Dispose()
        {
            try
            {
                _monitorTask?.Wait();
            }
            catch (AggregateException ex) when (ex.InnerException is TaskCanceledException)
            {
                // Safe to ignore — task was cancelled
            }

            _computer.Close();
        }
    }

    internal class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer _computer)
        {
            _computer.Traverse(this);
        }
        public void VisitHardware(IHardware hardware)
        {
            hardware.Update();
            foreach (IHardware subHardware in hardware.SubHardware) subHardware.Accept(this);
        }

        public void VisitSensor(ISensor sensor) { }
        public void VisitParameter(IParameter parameter) { }
    }
}
