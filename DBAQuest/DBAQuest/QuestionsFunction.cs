using DBAQuest.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace DBAQuest;

public class QuestionsFunction
{
    private readonly QuestionRepository _questionRepository;

    public QuestionsFunction(QuestionRepository questionRepository)
    {
        _questionRepository = questionRepository;
    }

    [Function("GetQuestions")]
    public async Task<IActionResult> Run(
        [HttpTrigger(
            AuthorizationLevel.Function,
            "get",
            Route = "questions")]
        HttpRequest req)
    {
        var questions =
            await _questionRepository.GetQuestionsAsync();

        return new OkObjectResult(questions);
    }
}