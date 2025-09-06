namespace NoteAgent.Models;

public class UserDetails
{
    public int Id { get; set; }
    public string Provider { get; set; }
    public string AccessToken { get; set; }
    public DateTime CreatedOn { get; set; }
    public DateTime UpdatedOn { get; set; }
    public User? User { get; set; }
    public int UserId { get; set; }
}