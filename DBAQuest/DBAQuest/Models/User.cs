namespace DBAQuest.Models;

public class User
{
    public int UserID { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedUTC { get; set; }
    public bool IsActive { get; set; }
}