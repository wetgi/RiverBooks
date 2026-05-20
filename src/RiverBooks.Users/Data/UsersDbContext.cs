using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RiverBooks.SharedKernel;
using RiverBooks.Users.Domain;

namespace RiverBooks.Users.Data;
internal class UsersDbContext : IdentityDbContext
{
  private readonly IDomainEventDispatcher? _dispatcher;

  public UsersDbContext(DbContextOptions<UsersDbContext> options,
    IDomainEventDispatcher? dispatcher) : base(options)
  {
    _dispatcher = dispatcher;
  }

  public DbSet<ApplicationUser> ApplicationUsers { get; set; }
  public DbSet<UserStreetAddress> UserStreetAddresses { get; set; }

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.HasDefaultSchema("Users");

    modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

    base.OnModelCreating(modelBuilder);
  }

  protected override void ConfigureConventions(
  ModelConfigurationBuilder configurationBuilder)
  {
    configurationBuilder.Properties<decimal>()
        .HavePrecision(18, 6);
  }

  public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
  {
    // Dispatch domain events BEFORE base.SaveChangesAsync so handler mutations
    // are part of the same transaction. Loop because handlers can raise new events.
    if (_dispatcher != null)
    {
      const int maxIterations = 10;
      for (int i = 0; i < maxIterations; i++)
      {
        var entitiesWithEvents = ChangeTracker.Entries<IHaveDomainEvents>()
          .Select(e => e.Entity)
          .Where(e => e.DomainEvents.Any())
          .ToArray();

        if (entitiesWithEvents.Length == 0) break;
        if (i == maxIterations - 1)
        {
          throw new InvalidOperationException(
            "Domain event dispatch exceeded max iterations; check for handlers that recursively raise events.");
        }

        await _dispatcher.DispatchAndClearEvents(entitiesWithEvents);
      }
    }

    return await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }
}
