using Newtonsoft.Json;
using System.Runtime.Versioning;

using EInkDashboard.SerialManager;

using EInkDashboard.Monitoring.GameDataMonitoring;
using EInkDashboard.Monitoring.SpotifyDataMonitoring;
using EInkDashboard.Monitoring.SystemDataMonitoring;
using EInkDashboard.Monitoring.WeatherDataMonitoring;

namespace EInkDashboardDaemon.Aggregator
{
    // Singleton class for aggregating data from various sources
    [SupportedOSPlatform("windows")]
    internal class DataAggregator : IDisposable
    {
         private readonly AggregatedData _aggregatedData = new(
                new WeatherData(),
                new SystemData(),
                new GameData(),
                new SpotifyData()
            );

        private readonly object _weatherDataLock = new();
        private readonly object _systemDataLock = new();
        private readonly object _gameDataLock = new();
        private readonly object _spotifyDataLock = new();

        private readonly WeatherDataMonitor _weatherDataMonitor;
        private readonly SystemDataMonitor _systemDataMonitor;
        private readonly GameDataMonitor _gameDataMonitor;
        private readonly SpotifyDataMonitor _spotifyDataMonitor;

        private readonly CancellationTokenSource _cts = new();

        private SerialCom? _serialCom;
        private int _ackSkipCount = 0;

        public DataAggregator() {
            _weatherDataMonitor = new WeatherDataMonitor(_aggregatedData.WeatherData, _weatherDataLock, _cts.Token);
            _systemDataMonitor = new SystemDataMonitor(_aggregatedData.SystemData, _systemDataLock, _cts.Token);
            _gameDataMonitor = new GameDataMonitor(_aggregatedData.GameData, _gameDataLock, _cts.Token);
            _spotifyDataMonitor = new SpotifyDataMonitor(_aggregatedData.SpotifyData, _spotifyDataLock, _cts.Token);
        }

        private async Task ScanPortsAsync()
        {
            _serialCom = null;

            // Loop through available serial ports until we find our device
            while (_serialCom == null && !_cts.Token.IsCancellationRequested)
            {
                string[] ports = System.IO.Ports.SerialPort.GetPortNames();

                List<Task<SerialCom?>> scanTasks = [.. ports.Select(CheckSerialPort)];

                while (scanTasks.Count > 0 && !_cts.Token.IsCancellationRequested)
                {
                    Task<SerialCom?> completedTask = await Task.WhenAny(scanTasks);
                    scanTasks.Remove(completedTask);
                    SerialCom? result = await completedTask;
                    if (result != null)
                    {
                        _serialCom = result;
                        _serialCom.SetTimeout(2500);
                        return; // Exit once we find a valid port
                    }
                }
            }
        }

        private async Task<SerialCom?> CheckSerialPort(string port)
        {
            SerialCom? serialCom = null;
            try
            {
                serialCom = new(port, 115200, 500);

                if (!await serialCom.Open())
                    return null;

                DateTime startTime = DateTime.Now;

                // Read for 1s 
                while ((DateTime.Now - startTime).TotalMilliseconds < 1000 && !_cts.Token.IsCancellationRequested)
                {
                    string incomingData = serialCom.Read();
                    if (incomingData == "READY")
                    {
                        serialCom.Write("OK");
                        serialCom.Close();
                        return serialCom;
                    }
                }

                serialCom.Close();
                serialCom = null;
            }
            catch
            {
                // Ignore, port might not be available or not responding
                serialCom?.Close();
                serialCom = null;
            }

            return serialCom;
        }

        public async Task BeginMonitoring()
        {
            Console.WriteLine("Starting data aggregation...");

            _systemDataMonitor.BeginMonitoring();
            _gameDataMonitor.BeginMonitoring();
            _spotifyDataMonitor.BeginMonitoring();
            _weatherDataMonitor.BeginMonitoring();

            await ScanPortsAsync();
            await _serialCom!.Open();
        }

        public async Task SendDataToSerial()
        {
            if (_serialCom == null) throw new InvalidOperationException("Serial port not initialized. Call BeginMonitoring first.");

            string jsonData;

            lock (_weatherDataLock)
            lock (_systemDataLock)
            lock (_gameDataLock)
            lock (_spotifyDataLock)
            {
                jsonData = JsonConvert.SerializeObject(_aggregatedData);
            }

            try
            {
                _serialCom.Write(jsonData);
            }
            catch
            {
                Console.WriteLine("Failed to write to serial port. Retrying scan...");
                _serialCom.Close();
                await ScanPortsAsync();
                await _serialCom!.Open();
            }
        }

        public async Task WaitForAck()
        {
            if (_serialCom == null) throw new InvalidOperationException("Serial port not initialized. Call BeginMonitoring first.");

            try
            {   
                string line = _serialCom.Read();
                if (line == "OK")
                {
                    _ackSkipCount = 0;
                }
                else // If ack not received
                {
                    _ackSkipCount++;

                    if (_ackSkipCount >= 3)
                    {
                        Console.WriteLine("ACK retries exceeded. Closing serial port.");
                        _serialCom.Close();
                        await ScanPortsAsync();
                        await _serialCom!.Open();
                        _ackSkipCount = 0;
                    }
                    else
                    {
                        Console.WriteLine("No OK received. Skipping...");
                    }
                }
            }
            catch
            {
                Console.WriteLine("Failed to read from serial port. Retrying scan...");
                _serialCom.Close();
                await ScanPortsAsync();
                await _serialCom!.Open();
            }
        }

        public void Dispose()
        {
            _cts.Cancel();

            _systemDataMonitor.Dispose();
            _gameDataMonitor.Dispose();
            _spotifyDataMonitor.Dispose();
            
            _serialCom?.Close();
        }
    }


}
