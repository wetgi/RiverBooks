using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RiverBooks.OrderProcessing.Domain;
using RiverBooks.SharedKernel;

namespace RiverBooks.OrderProcessing.Infrastructure.Data;
internal class OrderProcessingDbContext : DbContext
{
  private readonly IDomainEventDispatcher? _dispatcher;

  public OrderProcessingDbContext(DbContextOptions<OrderProcessingDbContext> options,
    IDomainEventDispatcher? dispatcher) : base(options)
  {
    _dispatcher = dispatcher;
  }

  public DbSet<Order> Orders { get; set; } = null!;

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    modelBuilder.HasDefaultSchema("OrderProcessing");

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
