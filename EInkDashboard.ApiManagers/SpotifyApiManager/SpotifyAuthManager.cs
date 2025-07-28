using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using EInkDashboard.ApiManagers.HttpUtil;
using EInkDashboard.SecretsAccess;

namespace EInkDashboard.ApiManagers.SpotifyApiManager
{
    // Following singleton pattern https://csharpindepth.com/articles/singleton
    internal class SpotifyAuthManager
    {
        private static readonly Lazy<SpotifyAuthManager> _instance = new(() => new SpotifyAuthManager());
        public static SpotifyAuthManager Instance => _instance.Value;
        private SpotifyAuthManager() { }

        private static HttpClient _client = SharedHttpClient.GetClient();
        private const string _tokenUrl = "https://accounts.spotify.com/api/token";

        private Tuple<DateTime, string>? _accessToken;
        private string? _refreshToken;

        private string _clientId = Secrets.GetSpotifyClientId();
        private string _clientSecret = Secrets.GetSpotifyClientSecret();

        public async Task<string> GetAccessToken()
        {
            if (_refreshToken == null && _accessToken == null)
            {
                // If we don't have any tokens, we need to perform Authorization Code Flow
                await AuthorizeUser();
            }

            else if (DateTime.Now >= _accessToken?.Item1)
            {
                // If the access token is expired, we can use the refresh token to get a new one
                if (_refreshToken != null)
                {
                    await RequestAccessToken(new Dictionary<string, string>
                    {
                        { "grant_type", "refresh_token" },
                        { "refresh_token", _refreshToken },
                    });
                }
                else
                {
                    // If we don't have a refresh token, we need to perform Authorization Code Flow
                    await AuthorizeUser();
                }
            }

            return _accessToken?.Item2 ?? throw new Exception("Access token is not available.");
        }

        private async Task RequestAccessToken(Dictionary<string, string> authContent)
        {
            // Set content type to application/x-www-form-urlencoded
            var content = new FormUrlEncodedContent(authContent);

            _client.DefaultRequestHeaders.Clear();
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Base64Encode($"{_clientId}:{_clientSecret}"));

            HttpResponseMessage response = await _client.PostAsync(_tokenUrl, content);

            response.EnsureSuccessStatusCode();

            string responseContent = await response.Content.ReadAsStringAsync();
            SpotifyApiClasses.SpotifyAccessToken? responseBody = JsonConvert.DeserializeObject<SpotifyApiClasses.SpotifyAccessToken>(responseContent);

            if (responseBody == null) throw new Exception("Failed to deserialize response from Spotify API.");

            if (string.IsNullOrEmpty(responseBody.AccessToken) || responseBody.ExpiresIn <= 0)
            {
                throw new Exception("Failed to retrieve access token from Spotify API.");
            }

            _accessToken = new Tuple<DateTime, string>(DateTime.Now.AddSeconds(responseBody.ExpiresIn), responseBody.AccessToken);
            _refreshToken = responseBody.RefreshToken;
        }

        public async Task AuthorizeUser()
        {
            string redirectUri = "http://127.0.0.1:8888/callback";
            string scope = "user-read-playback-state user-read-currently-playing";
            string state = Guid.NewGuid().ToString(); // Random state to prevent CSRF attacks

            string authUrl = $"https://accounts.spotify.com/authorize?" +
                             $"client_id={_clientId}&" +
                             $"response_type=code&" +
                             $"redirect_uri={Uri.EscapeDataString(redirectUri)}&" +
                             $"scope={Uri.EscapeDataString(scope)}&" +
                             $"state={Uri.EscapeDataString(state)}";

            Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true }); // launches browser 

            string code = await WaitForUserAuth(state);

            await RequestAccessToken(new Dictionary<string, string>
            {
                { "grant_type", "authorization_code" },
                { "code", code },
                { "redirect_uri", redirectUri },
            });
        }

        private async Task<string> WaitForUserAuth(string state)
        {
            HttpListener listener = new();
            listener.Prefixes.Add("http://127.0.0.1:8888/callback/");
            listener.Start();

            HttpListenerContext context = await listener.GetContextAsync();
            string rawUrl = context.Request.RawUrl ?? string.Empty;
            string? responseState = HttpUtility.ParseQueryString(new Uri("http://127.0.0.1:8888" + rawUrl).Query).Get("state");

            if (string.IsNullOrEmpty(responseState) || responseState != Guid.Parse(state).ToString())
            {
                throw new Exception("State parameter mismatch or not found in the callback URL.");
            }

            string? code = HttpUtility.ParseQueryString(new Uri("http://127.0.0.1:8888" + rawUrl).Query).Get("code");
            if (string.IsNullOrEmpty(code))
            {
                throw new Exception("Authorization code not found in the callback URL.");
            }

            // Respond to browser
            string responseHtml = "<html><body>You can now close this window.</body></html>";
            byte[] buffer = Encoding.UTF8.GetBytes(responseHtml);
            context.Response.ContentLength64 = buffer.Length;
            await context.Response.OutputStream.WriteAsync(buffer);
            context.Response.Close();
            listener.Stop();

            return code;
        }

        private static string Base64Encode(string plainText)
        {
            var plainTextBytes = System.Text.Encoding.UTF8.GetBytes(plainText);
            return System.Convert.ToBase64String(plainTextBytes);
        }
    }
}
