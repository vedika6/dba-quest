using System.Data;
using DBAQuest.Models;
using DBAQuest.Services;

namespace DBAQuest.Repositories;

public class UserRepository
{
    private readonly DatabaseService _databaseService;

    public UserRepository(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task<User> RegisterUserAsync(
        string externalIdentity,
        string displayName)
    {
        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = "quest.usp_RegisterUser";
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.Add(
            "@ExternalIdentity", SqlDbType.NVarChar, 255)
            .Value = externalIdentity;

        command.Parameters.Add(
            "@DisplayName", SqlDbType.NVarChar, 100)
            .Value = displayName;

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            throw new InvalidOperationException(
                "User registration returned no record.");
        }

        return new User
        {
            UserID = reader.GetInt32(
                reader.GetOrdinal("UserID")),

            DisplayName = reader.GetString(
                reader.GetOrdinal("DisplayName")),

            CreatedUTC = DateTime.SpecifyKind(
                reader.GetDateTime(
                    reader.GetOrdinal("CreatedUTC")),
                DateTimeKind.Utc),

            IsActive = reader.GetBoolean(
                reader.GetOrdinal("IsActive"))
        };
    }
}