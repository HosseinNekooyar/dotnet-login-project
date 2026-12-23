using dotnet_login_project.Entities;
using Microsoft.EntityFrameworkCore;

namespace dotnet_login_project.Data
{
    public class UserDbContext(DbContextOptions<UserDbContext> Options) : DbContext(Options)
    {
        public DbSet<User> Users => Set<User>();
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Project>(entity =>
            {
                entity.Property(p => p.Name).HasMaxLength(120).IsRequired();
                entity.Property(p => p.Description).HasMaxLength(2000);
                entity.HasMany(p => p.Tasks)
                    .WithOne(t => t.Project)
                    .HasForeignKey(t => t.ProjectId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProjectTask>(entity =>
            {
                entity.Property(t => t.Title).HasMaxLength(160).IsRequired();
                entity.Property(t => t.Description).HasMaxLength(2000);
            });
        }
    }
}
