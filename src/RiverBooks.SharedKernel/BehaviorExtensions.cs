using System.Reflection;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace RiverBooks.SharedKernel;

public static class BehaviorExtensions
{
  public static IServiceCollection AddMediatRLoggingBehavior(this IServiceCollection services)
  {
    services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
    return services;
  }

  /// <summary>
  /// Don't forget to register the validators!
  /// </summary>
  /// <param name="services"></param>
  /// <returns></returns>
  public static IServiceCollection AddMediatRFluentValidationBehavior(this IServiceCollection services)
  {
    services.AddScoped(typeof(IPipelineBehavior<,>), typeof(FluentValidationBehavior<,>));

    return services;
  }

  public static IServiceCollection AddTransactionBehavior(this IServiceCollection services)
  {
    // Register the concrete class once, then expose it through the public interface so the
    // behavior and any handler that injects ITransactionContext share the same scoped instance.
    services.AddScoped<TransactionContext>();
    services.AddScoped<ITransactionContext>(sp => sp.GetRequiredService<TransactionContext>());
    services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
    return services;
  }

  public static IServiceCollection AddValidatorsFromAssemblyContaining<T>(this IServiceCollection services)
  {
    // Get the assembly containing the specified type
    var assembly = typeof(T).GetTypeInfo().Assembly;

    // Find all validator types in the assembly
    var validatorTypes = assembly.GetTypes()
        .Where(t => t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>)))
        .ToList();

    // Register each validator with its implemented interfaces
    foreach (var validatorType in validatorTypes)
    {
      var implementedInterfaces = validatorType.GetInterfaces()
          .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>));

      foreach (var implementedInterface in implementedInterfaces)
      {
        services.AddTransient(implementedInterface, validatorType);
      }
    }

    return services;
  }
}

