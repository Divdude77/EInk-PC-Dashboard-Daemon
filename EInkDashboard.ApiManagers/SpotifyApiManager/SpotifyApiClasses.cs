using Newtonsoft.Json;

namespace EInkDashboard.ApiManagers.SpotifyApiManager
{
    public static class SpotifyApiClasses
    {
        public class SpotifyAccessToken
        {
            [JsonProperty("access_token")]
            public string AccessToken { get; set; }
            [JsonProperty("token_type")]
            public string TokenType { get; set; }
            [JsonProperty("expires_in")]
            public int ExpiresIn { get; set; }
            [JsonProperty("scope")]
            public string Scope { get; set; }
            [JsonProperty("refresh_token")]
            public string RefreshToken { get; set; }
        }

        public class SpotifyCurrentlyPlaying
        {
            [JsonProperty("currently_playing_type")]
            public string CurrentlyPlayingType { get; set; }
            [JsonProperty("item")]
            public SpotifyPlayingItem Item { get; set; }
        }

        public class SpotifyPlayingItem
        {
            [JsonProperty("name")]
            public string Name { get; set; }

            // Fields relevant to currently_playing_type "track"
            [JsonProperty("album")]
            public SpotifyAlbum? Album { get; set; }
            [JsonProperty("artists")]
            public List<SpotifyArtist>? Artists { get; set; }

            // Fields relevant to currently_playing_type "episode"
            [JsonProperty("show")]
            public SpotifyShow? Show { get; set; }
        }

        public class SpotifyAlbum
        {
            [JsonProperty("images")]
            public List<SpotifyImage> Images { get; set; }
        }

        public class SpotifyImage
        {
            [JsonProperty("url")]
            public string Url { get; set; }
            [JsonProperty("width")]
            public int Width { get; set; }
            [JsonProperty("height")]
            public int Height { get; set; }
        }

        public class SpotifyArtist
        {
            [JsonProperty("name")]
            public string Name { get; set; }
        }

        public class SpotifyShow
        {
            [JsonProperty("name")]
            public string Name { get; set; }
            [JsonProperty("images")]
            public List<SpotifyImage> Images { get; set; }
            [JsonProperty("publisher")]
            public string Publisher { get; set; }

        }
    }
}
