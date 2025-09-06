namespace NoteAgent.Models
{
    public class User
    {
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? VerificationCode { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime UpdatedOn { get; set; }
        public ICollection<UserDoc>? Docs { get; set; }
        public UserDetails? UserDetails  { get; set; }
        public bool IsVerified { get; set; } = false;
    }
}
