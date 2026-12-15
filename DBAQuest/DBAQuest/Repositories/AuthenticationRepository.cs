using System.Data;
using DBAQuest.Services;
using DBAQuest.Models;

namespace DBAQuest.Repositories;

public class AuthenticationRepository
{
    private readonly DatabaseService _databaseService;

    public AuthenticationRepository(
        DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task CreateOAuthStateAsync(
        byte[] stateHash,
        byte[] browserBindingHash,
        string codeVerifier)
    {
        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = "quest.usp_CreateOAuthState";
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add(
            "@StateHash", SqlDbType.Binary, 32)
            .Value = stateHash;

        command.Parameters.Add(
            "@BrowserBindingHash", SqlDbType.Binary, 32)
            .Value = browserBindingHash;

        command.Parameters.Add(
            "@CodeVerifier", SqlDbType.VarChar, 128)
            .Value = codeVerifier;

        await command.ExecuteNonQueryAsync();
    }

    public async Task<string> ConsumeOAuthStateAsync(
        byte[] stateHash,
        byte[] browserBindingHash)
    {
        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = "quest.usp_ConsumeOAuthState";
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add(
            "@StateHash", SqlDbType.Binary, 32)
            .Value = stateHash;

        command.Parameters.Add(
            "@BrowserBindingHash", SqlDbType.Binary, 32)
            .Value = browserBindingHash;

        var result = await command.ExecuteScalarAsync();

        return result as string
            ?? throw new InvalidOperationException(
                "OAuth state returned no code verifier.");
    }
    public async Task<UserSession> CreateUserSessionAsync(
    int userId,
    byte[] tokenHash)
    {
        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = "quest.usp_CreateUserSession";
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add(
            "@UserID", SqlDbType.Int)
            .Value = userId;

        command.Parameters.Add(
            "@TokenHash", SqlDbType.Binary, 32)
            .Value = tokenHash;

        await using var reader =
            await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            throw new InvalidOperationException(
                "Session creation returned no record.");
        }

        return new UserSession
        {
            SessionID = reader.GetInt64(
                reader.GetOrdinal("SessionID")),

            UserID = reader.GetInt32(
                reader.GetOrdinal("UserID")),

            CreatedUTC = DateTime.SpecifyKind(
                reader.GetDateTime(
                    reader.GetOrdinal("CreatedUTC")),
                DateTimeKind.Utc),

            ExpiresUTC = DateTime.SpecifyKind(
                reader.GetDateTime(
                    reader.GetOrdinal("ExpiresUTC")),
                DateTimeKind.Utc)
        };
    }
    public async Task<UserSession?> ValidateUserSessionAsync(
    byte[] tokenHash)
    {
        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = "quest.usp_ValidateUserSession";
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add(
            "@TokenHash", SqlDbType.Binary, 32)
            .Value = tokenHash;

        await using var reader =
            await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new UserSession
        {
            SessionID = reader.GetInt64(
                reader.GetOrdinal("SessionID")),

            UserID = reader.GetInt32(
                reader.GetOrdinal("UserID")),

            DisplayName = reader.GetString(
                reader.GetOrdinal("DisplayName")),

            CreatedUTC = DateTime.SpecifyKind(
                reader.GetDateTime(
                    reader.GetOrdinal("CreatedUTC")),
                DateTimeKind.Utc),

            ExpiresUTC = DateTime.SpecifyKind(
                reader.GetDateTime(
                    reader.GetOrdinal("ExpiresUTC")),
                DateTimeKind.Utc)
        };
    }
    public async Task<int> RevokeUserSessionAsync(
    byte[] tokenHash)
    {
        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = "quest.usp_RevokeUserSession";
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add(
            "@TokenHash", SqlDbType.Binary, 32)
            .Value = tokenHash;

        var result = await command.ExecuteScalarAsync();

        return result is int sessionsRevoked
            ? sessionsRevoked
            : throw new InvalidOperationException(
                "Session revocation returned no result.");
    }
    public async Task<(int OAuthStatesDeleted,
                   int UserSessionsDeleted)>
    CleanupAuthenticationAsync()
    {
        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText =
            "quest.usp_CleanupAuthentication";

        command.CommandType = CommandType.StoredProcedure;

        await using var reader =
            await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            throw new InvalidOperationException(
                "Authentication cleanup returned no result.");
        }

        return
        (
            reader.GetInt32(
                reader.GetOrdinal("OAuthStatesDeleted")),

            reader.GetInt32(
                reader.GetOrdinal("UserSessionsDeleted"))
        );
    }
}