using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Security.Cryptography;
using System.Text;

namespace DBAQuest.Services;

public class GitHubAuthService
{
    private readonly HttpClient _httpClient;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _redirectUri;

    public GitHubAuthService(HttpClient httpClient)
    {
        _httpClient = httpClient;

        _clientId = GetRequiredSetting("GITHUB_CLIENT_ID");
        _clientSecret = GetRequiredSetting("GITHUB_CLIENT_SECRET");
        _redirectUri = GetRequiredSetting("GITHUB_REDIRECT_URI");
    }

    private static string GetRequiredSetting(string name)
    {
        return Environment.GetEnvironmentVariable(name)
            ?? throw new InvalidOperationException(
                $"{name} is not configured.");
    }

    public static string GenerateState()
    {
        return Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));
    }

    public static string GenerateCodeVerifier()
    {
        return Base64UrlEncode(
            RandomNumberGenerator.GetBytes(32));
    }

    public static string GenerateCodeChallenge(
        string codeVerifier)
    {
        byte[] hash = SHA256.HashData(
            Encoding.ASCII.GetBytes(codeVerifier));

        return Base64UrlEncode(hash);
    }
    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
    public string BuildAuthorizationUrl(
    string state,
    string codeChallenge)
    {
        return "https://github.com/login/oauth/authorize"
            + $"?client_id={Uri.EscapeDataString(_clientId)}"
            + $"&redirect_uri={Uri.EscapeDataString(_redirectUri)}"
            + $"&state={Uri.EscapeDataString(state)}"
            + $"&code_challenge={Uri.EscapeDataString(codeChallenge)}"
            + "&code_challenge_method=S256";
    }
    public async Task<string> ExchangeCodeAsync(
        string code,
        string codeVerifier)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://github.com/login/oauth/access_token");

        request.Headers.Accept.ParseAdd("application/json");

        request.Content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["client_id"] = _clientId,
                ["client_secret"] = _clientSecret,
                ["code"] = code,
                ["redirect_uri"] = _redirectUri,
                ["code_verifier"] = codeVerifier
            });

        using var response =
            await _httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<GitHubTokenResponse>();

        if (string.IsNullOrWhiteSpace(result?.AccessToken))
        {
            throw new InvalidOperationException(
                "GitHub token exchange failed.");
        }

        return result.AccessToken;
    }

    public async Task<GitHubUserResponse> GetUserAsync(
    string accessToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "https://api.github.com/user");

        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", accessToken);

        request.Headers.UserAgent.ParseAdd("DBAQuest");
        request.Headers.Accept.ParseAdd(
            "application/vnd.github+json");

        using var response =
            await _httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();

        var user = await response.Content
            .ReadFromJsonAsync<GitHubUserResponse>();

        if (user == null || user.Id <= 0 ||
            string.IsNullOrWhiteSpace(user.Login))
        {
            throw new InvalidOperationException(
                "GitHub user identity could not be verified.");
        }

        return user;
    }

    public class GitHubUserResponse
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("login")]
        public string Login { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private class GitHubTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }
    }
}