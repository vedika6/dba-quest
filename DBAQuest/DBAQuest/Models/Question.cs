namespace DBAQuest.Models;

public class Question
{
    public int QuestionID { get; set; }
    public string QuestionCode { get; set; } = string.Empty;
    public int TopicID { get; set; }
    public string Track { get; set; } = string.Empty;
    public string TopicName { get; set; } = string.Empty;
    public string QuestionText { get; set; } = string.Empty;
    public byte Difficulty { get; set; }
    public int XPValue { get; set; }

    public List<QuestionOption> Options { get; set; } = new();
}