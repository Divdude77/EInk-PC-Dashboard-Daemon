using System.Text;

using Newtonsoft.Json;
using EInkDashboard.ApiManagers.HttpUtil;

namespace EInkDashboard.ApiManagers.SpotifyApiManager
{
    // Following singleton pattern https://csharpindepth.com/articles/singleton
    public sealed class SpotifyApi
    {
        private static readonly Lazy<SpotifyApi> lazy =
            new(() => new SpotifyApi());
        public static SpotifyApi Instance { get { return lazy.Value; } }

        private readonly static HttpClient _client = SharedHttpClient.GetClient();
        private readonly static SpotifyAuthManager _authManager = SpotifyAuthManager.Instance;

        private static async Task<string> MakeGetRequestAsync(string url)
        {
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", await _authManager.GetAccessToken());
            HttpResponseMessage response = await _client.GetAsync(url);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<SpotifyApiClasses.SpotifyCurrentlyPlaying?> GetCurrentlyPlaying()
        {
            string response = await MakeGetRequestAsync("https://api.spotify.com/v1/me/player/currently-playing");
            return JsonConvert.DeserializeObject<SpotifyApiClasses.SpotifyCurrentlyPlaying?>(response);
        }

        public async Task<byte[]> GetCurrentlyPlayingImage(string imageUrl)
        {
            return await _client.GetByteArrayAsync(imageUrl);
        }

        private SpotifyApi() { }
    }
}
