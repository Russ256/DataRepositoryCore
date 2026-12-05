namespace DataRepositoryCore;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Repository that returns tracked entities that can be updated.
/// </summary>
/// <typeparam name="TEntity">The type of entity this repository returns</typeparam>
/// <typeparam name="TKey">The type of the entity key</typeparam>
public class DataRepository<TEntity, TKey>(IDataContext dataContext, ILogger<DataRepository<TEntity, TKey>>? logger = null)
    : ReadDataRepository<TEntity, TKey>(dataContext, logger), IDataRepository<TEntity, TKey>
    where TEntity : class, IEntity<TKey>
{

    /// <inheritdoc />
    public void Add(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (Logger is not null && Logger.IsEnabled(LogLevel.Trace))
        {
            Logger.LogTrace("Adding entity id {EntityId}", entity.Id);
        }

        DataContext.AddEntity(entity);
    }

    /// <inheritdoc />
    public override IQueryable<TEntity> AsQueryable()
    {
        if (Logger is not null && Logger.IsEnabled(LogLevel.Trace))
        {
            Logger.LogTrace("Returning tracked IQueryable");
        }

        return Entities.AsQueryable().AsTracking();
    }

    /// <inheritdoc />
    public void Delete(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (Logger is not null && Logger.IsEnabled(LogLevel.Trace))
        {
            Logger.LogTrace("Deleting entity id {EntityId}", entity.Id);
        }

        Entities.Remove(entity);
    }

    /// <inheritdoc />
    public ValueTask<TEntity?> FindAsync(TKey id, CancellationToken cancellationToken = default)
    {
        if (Logger is not null && Logger.IsEnabled(LogLevel.Trace))
        {
            Logger.LogTrace("Finding entity id {EntityId}", id);
        }

        return Entities.FindAsync([id], cancellationToken);
    }
}
