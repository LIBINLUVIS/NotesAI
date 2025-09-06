namespace NoteAgent.DTOs;

public class AuthResponse
{
    public string Email { get; set; }
    public DateTime AccessTokenExpiry { get; set; }
    public string AccessToken { get; set; }
    public string UserProfile { get; set; }
}