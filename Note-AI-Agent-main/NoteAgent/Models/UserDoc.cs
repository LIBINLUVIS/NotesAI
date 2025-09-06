namespace NoteAgent.Models
{
    public class UserDoc
    {
        public int UserDocId { get; set; }
        public string? DocId { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? UpdatedOn { get; set; }
        public string? DocTitle { get; set; }
        public bool IsEnded { get; set; } = false;
        public User? User { get; set; }
        public string? UserName { get; set; }
        public int ContentCount { get; set; } = 0;
    }
}
