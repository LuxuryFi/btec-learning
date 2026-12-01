
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DigitalAccessibilityResearch1.Models
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<LearningBookmark> LearningBookmarks => Set<LearningBookmark>();
        public DbSet<TaskAttempt> TaskAttempts => Set<TaskAttempt>();
        public DbSet<LearningContentEntity> LearningContents => Set<LearningContentEntity>();
        public DbSet<LoginStreak> LoginStreaks => Set<LoginStreak>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<LearningBookmark>()
                .HasIndex(x => new { x.UserId, x.LessonId })
                .IsUnique();

            modelBuilder.Entity<LoginStreak>()
                .HasIndex(x => x.UserId)
                .IsUnique();
        }


    }
}
