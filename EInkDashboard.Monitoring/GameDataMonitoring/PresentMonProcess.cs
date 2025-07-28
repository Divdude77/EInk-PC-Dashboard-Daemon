using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;

namespace EInkDashboard.Monitoring.GameDataMonitoring
{
    internal class PresentMonProcess : IDisposable
    {
        private readonly ProcessStartInfo _psi = new()
        {
            FileName = "PresentMon-2.3.1-x64.exe",
            Arguments = "--stop_existing_session --output_stdout",
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        private readonly Process _presentMon = new();

        private readonly GameData _gameData;

        private readonly object _lock;

        public PresentMonProcess(int processId, GameData gameData, object gameDataLock)
        {
            _psi.Arguments += $" --process_id {processId}";
            _gameData = gameData;
            _lock = gameDataLock;

            _presentMon.EnableRaisingEvents = true;
            _presentMon.Exited += (sender, args) =>
            {
                Console.WriteLine("PresentMon process exited.");
            };
        }

        public void BeginPresentMon()
        {
            try
            {
                _presentMon.StartInfo = _psi;
                _presentMon.OutputDataReceived += (sender, args) =>
                {
                    if (string.IsNullOrWhiteSpace(args.Data)) return;

                    List<string> dataParts = args.Data.Split(',').Select(part => part.Trim()).ToList();
                    if (dataParts[0] == "Application") return; // Skip header line

                    try
                    {
                        lock (_lock)
                        {
                            _gameData.AddFps(1000 / float.Parse(dataParts[10]));
                        }
                    }

                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error parsing FPS data: {ex.Message}");
                        return;
                    }
                };

                _presentMon.ErrorDataReceived += (sender, args) =>
                {
                    if (string.IsNullOrWhiteSpace(args.Data)) return;
                    Console.WriteLine($"Error: {args.Data}");
                };

                _presentMon.Start();
                _presentMon.BeginOutputReadLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting PresentMon process: {ex.Message}");
                return;
            }

            Console.WriteLine("PresentMon process started.");
        }

        public void Dispose()
        {
            try
            {
                var endPsi = new ProcessStartInfo
                {
                    FileName = "PresentMon-2.3.1-x64.exe",
                    Arguments = "--terminate_existing_session",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                };

                using var endProc = Process.Start(endPsi);
                endProc?.WaitForExit(2000);

                if (!_presentMon.HasExited)
                {
                    _presentMon.WaitForExit(2000);
                }

                _presentMon.Dispose();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during PresentMon disposal: {ex.Message}");
            }
        }
    }
}
