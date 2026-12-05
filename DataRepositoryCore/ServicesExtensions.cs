namespace DataRepositoryCore;

using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>Registers repository services with dependency injection.</summary>
public static class ServicesExtension
{
    /// <summary>
    /// Adds generic repositories as scoped services, unless a registration already exists for a repository interface,
    /// so calling this more than once is safe and earlier registrations take precedence.
    /// Note: An implementation of IDataContext needs to be added to the service collection for these to work.
    /// </summary>
    /// <param name="services">The collection to which scoped repositories are added.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddDataRepositories(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped(typeof(IDataRepository<,>), typeof(DataRepository<,>));
        services.TryAddScoped(typeof(IReadDataRepository<,>), typeof(ReadDataRepository<,>));

        return services;
    }

    /// <summary>
    /// Adds generic repositories and resolves <see cref="IDataContext" /> from the registered <typeparamref name="TContext" />,
    /// so repositories and code that injects <typeparamref name="TContext" /> share one context instance in each scope.
    /// </summary>
    /// <typeparam name="TContext">The context type, registered separately, for example with <c>AddDbContext&lt;TContext&gt;</c>.</typeparam>
    /// <param name="services">The collection to which scoped repositories are added.</param>
    /// <returns>The same service collection.</returns>
    /// <remarks>An existing <see cref="IDataContext" /> registration is kept.</remarks>
    public static IServiceCollection AddDataRepositories<TContext>(this IServiceCollection services)
        where TContext : class, IDataContext
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped<IDataContext>(provider => provider.GetRequiredService<TContext>());

        return services.AddDataRepositories();
    }
}
