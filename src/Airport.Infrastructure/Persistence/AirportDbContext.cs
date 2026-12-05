using Airport.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Airport.Infrastructure.Persistence;

public class AirportDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AirportDbContext(DbContextOptions<AirportDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity's own mapping first, so configurations in this project can build on it.
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AirportDbContext).Assembly);
    }
}