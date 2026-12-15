using System.Data;
using DBAQuest.Models;
using DBAQuest.Services;

namespace DBAQuest.Repositories;

public class QuestionRepository
{
    private readonly DatabaseService _databaseService;

    public QuestionRepository(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task<List<Question>> GetQuestionsAsync()
    {
        var questions = new Dictionary<int, Question>();

        await using var connection =
            await _databaseService.OpenConnectionAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = "quest.usp_GetQuestions";
        command.CommandType = CommandType.StoredProcedure;

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            int questionID = reader.GetInt32(
                reader.GetOrdinal("QuestionID"));

            if (!questions.TryGetValue(questionID, out var question))
            {
                question = new Question
                {
                    QuestionID = questionID,
                    QuestionCode = reader.GetString(
                        reader.GetOrdinal("QuestionCode")),
                    TopicID = reader.GetInt32(
                        reader.GetOrdinal("TopicID")),
                    Track = reader.GetString(
                        reader.GetOrdinal("Track")),
                    TopicName = reader.GetString(
                        reader.GetOrdinal("TopicName")),
                    QuestionText = reader.GetString(
                        reader.GetOrdinal("QuestionText")),
                    Difficulty = reader.GetByte(
                        reader.GetOrdinal("Difficulty")),
                    XPValue = reader.GetInt32(
                        reader.GetOrdinal("XPValue"))
                };

                questions.Add(questionID, question);
            }

            question.Options.Add(new QuestionOption
            {
                OptionOrder = reader.GetByte(
                    reader.GetOrdinal("OptionOrder")),
                OptionText = reader.GetString(
                    reader.GetOrdinal("OptionText"))
            });
        }

        return questions.Values.ToList();
    }
}