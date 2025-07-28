using EInkDashboard.ApiManagers.SpotifyApiManager;

using System.Runtime.Versioning;

namespace EInkDashboard.Monitoring.SpotifyDataMonitoring
{
    [SupportedOSPlatform("windows")]
    public class SpotifyDataMonitor : MonitorBase<SpotifyData>
    {
        private readonly static SpotifyApi _spotifyApi = SpotifyApi.Instance;

        public SpotifyDataMonitor(SpotifyData spotifyData, object spotifyDataLock, CancellationToken cancellationToken) : base(spotifyData, spotifyDataLock, cancellationToken) { }

        public override void BeginMonitoring()
        {
            Console.WriteLine("Monitoring spotify...");
            _monitorTask = Task.Run(() => MonitorSpotifyData(), _ct);
        }

        private async Task MonitorSpotifyData()
        {
            while (!_ct.IsCancellationRequested)
            {
                try
                {
                    var currentlyPlaying = await _spotifyApi.GetCurrentlyPlaying();

                    lock (_lock)
                    {
                        _data.Name = "--";
                        _data.Artists = "--";
                        _data.Image = "--";
                    }

                    if (currentlyPlaying != null)
                    {
                        if (currentlyPlaying.Item != null)
                        {
                            if (currentlyPlaying.CurrentlyPlayingType == "episode")
                            {
                                lock (_lock)
                                {
                                    _data.Name = currentlyPlaying.Item.Show?.Name ?? "--";
                                    _data.Artists = currentlyPlaying.Item.Show?.Publisher ?? "--";
                                }
                            }
                            else if (currentlyPlaying.CurrentlyPlayingType == "track")
                            {
                                lock (_lock)
                                {
                                    _data.Name = currentlyPlaying.Item.Name;
                                    _data.Artists = string.Join(", ", currentlyPlaying.Item.Artists?.Select(a => a.Name) ?? new List<string> { "--" });
                                }

                                string? imageUrl = currentlyPlaying.Item.Album?.Images.FirstOrDefault(img => img.Width == 640 && img.Height == 640)?.Url;
                                string? image = null;

                                if (imageUrl != null)
                                {
                                    byte[] imagesBytes = await _spotifyApi.GetCurrentlyPlayingImage(imageUrl!);
                                    image = BitmapHelper.ConvertBytesToBitmapBase64(imagesBytes);
                                }

                                _data.Image = image ?? "--";
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error fetching Spotify data: {ex.Message}");
                }

                Task.Delay(1000, _ct).Wait();
            }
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
        }
    }
}
