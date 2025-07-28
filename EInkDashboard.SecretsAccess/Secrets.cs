using Microsoft.Extensions.Configuration;

namespace EInkDashboard.SecretsAccess;

// Store all secrets using .NET User Secrets
public static class Secrets
{
    private class SecretsMaker;

    private static readonly IConfiguration _config = new ConfigurationBuilder()
        .AddUserSecrets<SecretsMaker>()
        .Build();
    
    public static string GetSpotifyClientId() 
    {
        return _config["Spotify:ClientId"] ?? throw new InvalidOperationException("Spotify ClientId not found in user secrets.");
    }
    
    public static string GetSpotifyClientSecret() 
    {
        return _config["Spotify:ClientSecret"] ?? throw new InvalidOperationException("Spotify ClientSecret not found in user secrets.");
    }
    
    public static string GetIpGeolocationApiKey() 
    {
        return _config["IpGeolocation:ApiKey"] ?? throw new InvalidOperationException("IP Geolocation API Key not found in user secrets.");
    }
    
    public static string GetOpenWeatherOneCallApiKey() 
    {
        return _config["OpenWeather:OneCallApiKey"] ?? throw new InvalidOperationException("OpenWeather OneCall API Key not found in user secrets.");
    }
}