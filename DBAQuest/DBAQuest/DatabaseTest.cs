using DBAQuest.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace DBAQuest;

public class DatabaseTest
{
    private readonly DatabaseService _databaseService;

    public DatabaseTest(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    [Function("DatabaseTest")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Function, "get")]
        HttpRequest req)
    {
        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = "SELECT DB_NAME();";

        var databaseName = await command.ExecuteScalarAsync();

        return new OkObjectResult(new
        {
            Status = "Connected",
            Database = databaseName
        });
    }
}