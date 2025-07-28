using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.Versioning;
using System.Text;
using System.Threading.Tasks;

namespace EInkDashboard.Monitoring.GameDataMonitoring
{
    [SupportedOSPlatform("windows")]
    public class GameDataMonitor : MonitorBase<GameData>
    {
        private PresentMonProcess? _presentMonProcess;

        private readonly List<string> _gamePaths =
            [
                "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Marvel's Spider-Man Remastered\\Spider-Man.exe",
                "C:\\Program Files (x86)\\Steam\\steamapps\\common\\Cyberpunk 2077\\bin\\x64\\Cyberpunk2077.exe",
                "C:\\Users\\Div\\AppData\\Local\\Ubisoft\\r6siege\\RainbowSix.exe",
                "C:\\Users\\Div\\AppData\\Local\\Roblox\\Versions\\version-78712d8739f34cb9\\RobloxPlayerBeta.exe",
                "C:\\Program Files (x86)\\Steam\\steamapps\\common\\PAYDAY 2\\payday2_win32_release.exe"
            ];

        private int? _currentGameProcessId;
        private readonly Queue<int> _runningGamesProcessIds = new();
        private readonly object _runningGamesProcessIdsLock = new();

        private readonly ManagementEventWatcher _startWatcher = new (new WqlEventQuery("SELECT * FROM Win32_ProcessStartTrace"));
        private readonly ManagementEventWatcher _stopWatcher = new (new WqlEventQuery("SELECT * FROM Win32_ProcessStopTrace"));

        public GameDataMonitor(GameData gameData, object gameDataLock, CancellationToken cancellationToken) : base(gameData, gameDataLock, cancellationToken) { }

        public override void BeginMonitoring()
        {
            _startWatcher.EventArrived += OnProcessStart;
            _stopWatcher.EventArrived += OnProcessStop;

            ScanGames();
            _startWatcher.Start();
            _stopWatcher.Start();

            Console.WriteLine("Listening for process start/stop via Win32_ProcessStartTrace...");
        }

        private void OnProcessStart(object sender, EventArrivedEventArgs e)
        {
            int pid = Convert.ToInt32(e.NewEvent["ProcessID"]);
            try
            {
                CheckProcess(Process.GetProcessById(pid));
            }
            catch
            {
                // Ignore, process doesn't exist anymore
            }
        }

        private void OnProcessStop(object sender, EventArrivedEventArgs e)
        {
            int pid = Convert.ToInt32(e.NewEvent["ProcessID"]);
            lock (_runningGamesProcessIdsLock)
            {
                if (_currentGameProcessId == pid)
                {
                    _presentMonProcess?.Dispose();
                    _presentMonProcess = null;
                    _currentGameProcessId = null;

                    lock (_lock)
                    {
                        _data.Clear();
                    }

                    Console.WriteLine($"Exited Game");

                    if (_runningGamesProcessIds.Count > 0)
                    {
                        CheckProcess(Process.GetProcessById(_runningGamesProcessIds.Dequeue()));
                    }
                }
            }
        }

        private void ScanGames()
        {
            var processes = Process.GetProcesses();
            foreach (var process in processes)
            {
                CheckProcess(process);
            }
        }

        private void CheckProcess(Process process)
        {
            try
            {
                if (process.HasExited) return; // Process has exited
                string? filePath = ProcessPathUtil.TryGetPath(process.Id);

                if (filePath is null) return; // Access denied or process not found
                if (!_gamePaths.Any(game => Normalize(filePath).Equals(Normalize(game)))) return; // Not a game we care about

                lock (_runningGamesProcessIdsLock)
                {
                    if (_currentGameProcessId is not null)
                    {
                        if (!_runningGamesProcessIds.Contains(process.Id) && process.Id != _currentGameProcessId.Value)
                            _runningGamesProcessIds.Enqueue(process.Id);
                        Console.WriteLine($"Already monitoring a game, added {process.ProcessName} to queue. Currently playing process id {_currentGameProcessId}");
                        return;
                    } // Already monitoring a game

                    _currentGameProcessId = process.Id;

                    lock (_lock)
                    {
                        _data.GameName = ProcessPathUtil.GetProcessDescription(filePath) ?? process.ProcessName;
                        _data.SetStartTime(process.StartTime);
                        _presentMonProcess = new PresentMonProcess(_currentGameProcessId!.Value, _data, _lock);
                    }

                    _presentMonProcess.BeginPresentMon();
                }
            }
            catch
            {
                // Access denied / not a game
            }
        }

        private static string Normalize(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar).ToLowerInvariant();
        
        public override void Dispose()
        {
            _startWatcher.Stop();
            _stopWatcher.Stop();
            _presentMonProcess?.Dispose();
        }
    }
}
