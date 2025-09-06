using Microsoft.EntityFrameworkCore;
using NoteAgent.Models;

namespace NoteAgent.Data
{
    public class NoteAIDataContext: DbContext
    {
        //public NoteAIDataContext()
        //{
            
        //}

        public NoteAIDataContext(DbContextOptions options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<UserDoc> UserDocs { get; set; }
        public DbSet<UserDetails> UserDetails { get; set; }

    }
}
