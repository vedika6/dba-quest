namespace DBAQuest.Models;

public class UserSession
{
    public long SessionID { get; set; }

    public int UserID { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public DateTime CreatedUTC { get; set; }

    public DateTime ExpiresUTC { get; set; }
}