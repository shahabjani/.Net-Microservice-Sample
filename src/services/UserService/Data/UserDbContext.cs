using Microsoft.EntityFrameworkCore;
using Shared.Common.Data;
using Shared.Common.Models;

namespace UserService.Data;

public class UserDbContext : ApplicationDbContext
{
    public UserDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // User-specific configurations can be added here
    }
}

