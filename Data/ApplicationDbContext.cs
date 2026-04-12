using Microsoft.EntityFrameworkCore;
using E_Voting.Models;

namespace E_Voting.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) 
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Candidate> Candidates { get; set; }
        public DbSet<Vote> Votes { get; set; }
        public DbSet<CandidateRequest> CandidateRequests { get; set; }
        public DbSet<UserEditRequest> UserEditRequests { get; set; }
        public DbSet<Province> Provinces { get; set; }
        public DbSet<District> Districts { get; set; }
        public DbSet<Election> Elections { get; set; }
        public DbSet<QuestionAnswer> QuestionAnswers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure User entity
            modelBuilder.Entity<User>()
                .HasKey(u => u.Id);
            
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Configure Vote entity
            modelBuilder.Entity<Vote>()
                .HasKey(v => v.Id);

            modelBuilder.Entity<Vote>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Vote>()
                .HasOne<Candidate>()
                .WithMany()
                .HasForeignKey(v => v.CandidateId)
                .OnDelete(DeleteBehavior.Cascade);

            // Seed admin user
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    Email = "admin@evoting.com",
                    PasswordHash = "AJd7PYQlUMvYMlKzPeWhqhYHdmJzNKsIKBzMDpW9JLbDfM7Y0bkjVLKNaEVwZjcTHw==", // password: Admin@123
                    FullName = "Administrator",
                    CreatedAt = new DateTime(2025, 11, 27),
                    HasVoted = false,
                    Role = "Admin"
                }
            );

            // Ensure provinces/districts and election can be seeded on startup programmatically
        }
    }
}

