using dotnet_login_project.Entities;
using Microsoft.EntityFrameworkCore;

namespace dotnet_login_project.Data
{
    public class UserDbContext(DbContextOptions<UserDbContext> Options) : DbContext(Options)
    {
        public DbSet<User> Users => Set<User>();
    }
}