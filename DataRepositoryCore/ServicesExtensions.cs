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
}
