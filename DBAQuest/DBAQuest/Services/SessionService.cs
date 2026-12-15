using System.Security.Cryptography;
using System.Text;
using DBAQuest.Models;
using DBAQuest.Repositories;

namespace DBAQuest.Services;

public class SessionService
{
    private readonly AuthenticationRepository
        _authenticationRepository;

    public SessionService(
        AuthenticationRepository authenticationRepository)
    {
        _authenticationRepository = authenticationRepository;
    }

    public static string GenerateSecureToken()
    {
        return Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));
    }

    public static byte[] HashToken(string token)
    {
        return SHA256.HashData(
            Encoding.UTF8.GetBytes(token));
    }

    public async Task<(string Token, UserSession Session)>
    CreateSessionAsync(int userId)
    {
        string token = GenerateSecureToken();

        byte[] tokenHash = HashToken(token);

        UserSession session =
            await _authenticationRepository
                .CreateUserSessionAsync(userId, tokenHash);

        return (token, session);
    }
    public async Task<UserSession?> ValidateSessionAsync(
    string? token)
    {
        if (string.IsNullOrWhiteSpace(token)
            || token.Length != 64
            || !token.All(Uri.IsHexDigit))
        {
            return null;
        }

        byte[] tokenHash = HashToken(token);

        return await _authenticationRepository
            .ValidateUserSessionAsync(tokenHash);
    }
    public async Task<int> RevokeSessionAsync(
    string? token)
    {
        if (string.IsNullOrWhiteSpace(token)
            || token.Length != 64
            || !token.All(Uri.IsHexDigit))
        {
            return 0;
        }

        byte[] tokenHash = HashToken(token);

        return await _authenticationRepository
            .RevokeUserSessionAsync(tokenHash);
    }
}