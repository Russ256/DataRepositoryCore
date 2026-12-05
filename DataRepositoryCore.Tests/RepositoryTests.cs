namespace DataRepositoryCore;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public class RepositoryTests
{
    private static TestContext CreateContext() => new(
        new DbContextOptionsBuilder<TestContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Test]
    public async Task ConstructorRejectsNullContext()
    {
        // Act
        ArgumentNullException? error = await Assert.That(() => new ReadDataRepository<Item, int>(null!)).Throws<ArgumentNullException>();

        // Assert
        await Assert.That(error!.ParamName).IsEqualTo("dataContext");
    }

    [Test]
    public async Task ReadQueriesFilterWithoutTracking()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.AddRange(new Item { Id = 1, Value = 10 }, new Item { Id = 2, Value = 20 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        ReadDataRepository<Item, int> repository = new(context);

        // Act
        bool hasTwenty = await repository.AnyAsync(x => x.Value == 20);
        bool hasThirty = await repository.AnyAsync(x => x.Value == 30);
        int count = await repository.CountAsync();
        int filteredCount = await repository.CountAsync(x => x.Value > 10);
        Item single = await repository.SingleAsync(x => x.Value == 20);
        int filteredResults = (await repository.WhereAsync(x => x.Value > 10)).Count;
        int arrayLength = (await repository.ToArrayAsync()).Length;
        int trackedCount = context.ChangeTracker.Entries().Count();

        // Assert
        await Assert.That(hasTwenty).IsTrue();
        await Assert.That(hasThirty).IsFalse();
        await Assert.That(count).IsEqualTo(2);
        await Assert.That(filteredCount).IsEqualTo(1);
        await Assert.That(single.Id).IsEqualTo(2);
        await Assert.That(filteredResults).IsEqualTo(1);
        await Assert.That(arrayLength).IsEqualTo(2);
        await Assert.That(trackedCount).IsEqualTo(0);
    }

    [Test]
    public async Task AggregateQueriesReturnExpectedValues()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.AddRange(new Item { Id = 1, Value = 10 }, new Item { Id = 2, Value = 20 });
        await context.SaveChangesAsync();
        ReadDataRepository<Item, int> repository = new(context);

        // Act
        double average = await repository.AverageAsync(x => x.Value);
        int sum = await repository.SumAsync(x => x.Value);
        int min = await repository.MinAsync(x => x.Value);
        int max = await repository.MaxAsync(x => x.Value);

        // Assert
        await Assert.That(average).IsEqualTo(15d);
        await Assert.That(sum).IsEqualTo(30);
        await Assert.That(min).IsEqualTo(10);
        await Assert.That(max).IsEqualTo(20);
    }

    [Test]
    public async Task RepositoryAggregatesSupportEveryNumericSelectorType()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.AddRange(
            new Item { Id = 1, Value = 10, Total = 3_000_000_000, Weight = 1.5f, Ratio = 0.25, Price = 2.50m, Optional = 4, OptionalPrice = 1.25m },
            new Item { Id = 2, Value = 20, Total = 1_000_000_000, Weight = 2.5f, Ratio = 0.75, Price = 7.50m, Optional = null, OptionalPrice = null });
        await context.SaveChangesAsync();
        ReadDataRepository<Item, int> repository = new(context);

        // Act
        long longSum = await repository.SumAsync(x => x.Total);
        double longAverage = await repository.AverageAsync(x => x.Total);
        float floatSum = await repository.SumAsync(x => x.Weight);
        float floatAverage = await repository.AverageAsync(x => x.Weight);
        double doubleSum = await repository.SumAsync(x => x.Ratio);
        double doubleAverage = await repository.AverageAsync(x => x.Ratio);
        decimal decimalSum = await repository.SumAsync(x => x.Price);
        decimal decimalAverage = await repository.AverageAsync(x => x.Price);
        int? nullableIntSum = await repository.SumAsync(x => x.Optional);
        double? nullableIntAverage = await repository.AverageAsync(x => x.Optional);
        decimal? nullableDecimalSum = await repository.SumAsync(x => x.OptionalPrice);
        decimal? nullableDecimalAverage = await repository.AverageAsync(x => x.OptionalPrice);
        long? nullableLongSum = await repository.SumAsync(x => (long?)x.Optional);
        double? nullableDoubleAverage = await repository.AverageAsync(x => (double?)x.Optional);
        float? nullableFloatSum = await repository.SumAsync(x => (float?)x.Optional);

        // Assert
        await Assert.That(longSum).IsEqualTo(4_000_000_000L);
        await Assert.That(longAverage).IsEqualTo(2_000_000_000d);
        await Assert.That(floatSum).IsEqualTo(4f);
        await Assert.That(floatAverage).IsEqualTo(2f);
        await Assert.That(doubleSum).IsEqualTo(1d);
        await Assert.That(doubleAverage).IsEqualTo(0.5d);
        await Assert.That(decimalSum).IsEqualTo(10m);
        await Assert.That(decimalAverage).IsEqualTo(5m);
        await Assert.That(nullableIntSum).IsEqualTo(4);
        await Assert.That(nullableIntAverage).IsEqualTo(4d);
        await Assert.That(nullableDecimalSum).IsEqualTo(1.25m);
        await Assert.That(nullableDecimalAverage).IsEqualTo(1.25m);
        await Assert.That(nullableLongSum).IsEqualTo(4L);
        await Assert.That(nullableDoubleAverage).IsEqualTo(4d);
        await Assert.That(nullableFloatSum).IsEqualTo(4f);
    }

    [Test]
    public async Task RepositoryLongCountAndAllEvaluateTheWholeSet()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.AddRange(new Item { Id = 1, Value = 10 }, new Item { Id = 2, Value = 20 });
        await context.SaveChangesAsync();
        ReadDataRepository<Item, int> repository = new(context);

        // Act
        long count = await repository.LongCountAsync();
        long filteredCount = await repository.LongCountAsync(x => x.Value > 10);
        bool allPositive = await repository.AllAsync(x => x.Value > 0);
        bool allLarge = await repository.AllAsync(x => x.Value > 10);

        // Assert
        await Assert.That(count).IsEqualTo(2L);
        await Assert.That(filteredCount).IsEqualTo(1L);
        await Assert.That(allPositive).IsTrue();
        await Assert.That(allLarge).IsFalse();
    }

    [Test]
    public async Task EmptyQueriesReturnNullOrThrowAsAppropriate()
    {
        // Arrange
        await using TestContext context = CreateContext();
        ReadDataRepository<Item, int> repository = new(context);

        // Act
        Item? first = await repository.FirstOrDefaultAsync();
        Item? single = await repository.SingleOrDefaultAsync();

        // Assert
        await Assert.That(first).IsNull();
        await Assert.That(single).IsNull();
        await Assert.That(async () => await repository.FirstAsync()).Throws<InvalidOperationException>();
        await Assert.That(async () => await repository.SingleAsync()).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task SingleQueriesRejectMultipleMatches()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.AddRange(new Item { Id = 1, Value = 10 }, new Item { Id = 2, Value = 10 });
        await context.SaveChangesAsync();
        ReadDataRepository<Item, int> repository = new(context);

        // Act and assert
        await Assert.That(async () => await repository.SingleAsync(x => x.Value == 10)).Throws<InvalidOperationException>();
        await Assert.That(async () => await repository.SingleOrDefaultAsync(x => x.Value == 10)).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task QueryHonorsCancelledToken()
    {
        // Arrange
        await using TestContext context = CreateContext();
        ReadDataRepository<Item, int> repository = new(context);
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        // Act and assert
        await Assert.That(async () => await repository.ToListAsync(cancellation.Token)).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task FindReturnsAlreadyTrackedInstance()
    {
        // Arrange
        await using TestContext context = CreateContext();
        Item item = new() { Id = 1, Value = 10 };
        context.Add(item);
        await context.SaveChangesAsync();
        item.Value = 20;
        DataRepository<Item, int> repository = new(context);

        // Act
        Item? found = await repository.FindAsync(1);

        // Assert
        await Assert.That(ReferenceEquals(item, found)).IsTrue();
        await Assert.That(found!.Value).IsEqualTo(20);
    }

    [Test]
    public async Task AddTracksEntityAsAdded()
    {
        // Arrange
        await using TestContext context = CreateContext();
        DataRepository<Item, int> repository = new(context);
        Item item = new() { Id = 1, Value = 10 };

        // Act
        repository.Add(item);

        // Assert
        await Assert.That(context.Entry(item).State).IsEqualTo(EntityState.Added);
    }

    [Test]
    public async Task FindReturnsTrackedEntityOrNull()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.Add(new Item { Id = 1, Value = 10 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        DataRepository<Item, int> repository = new(context);

        // Act
        Item? found = await repository.FindAsync(1);
        Item? missing = await repository.FindAsync(99);

        // Assert
        await Assert.That(found).IsNotNull();
        await Assert.That(found!.Id).IsEqualTo(1);
        await Assert.That(missing).IsNull();
        await Assert.That(context.Entry(found).State).IsEqualTo(EntityState.Unchanged);
    }

    [Test]
    public async Task WritableQueryTracksChangesForSaving()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.Add(new Item { Id = 1, Value = 10 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        DataRepository<Item, int> repository = new(context);

        // Act
        Item queried = await repository.SingleAsync();
        EntityState queryState = context.Entry(queried).State;
        queried.Value = 25;
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        Item reloaded = await repository.SingleAsync();

        // Assert
        await Assert.That(queryState).IsEqualTo(EntityState.Unchanged);
        await Assert.That(reloaded.Value).IsEqualTo(25);
    }

    [Test]
    public async Task DeleteMarksEntityDeletedAndRemovesItWhenSaved()
    {
        // Arrange
        await using TestContext context = CreateContext();
        Item item = new() { Id = 1, Value = 10 };
        context.Add(item);
        await context.SaveChangesAsync();
        DataRepository<Item, int> repository = new(context);

        // Act
        repository.Delete(item);
        EntityState deleteState = context.Entry(item).State;
        await context.SaveChangesAsync();
        bool any = await repository.AnyAsync();

        // Assert
        await Assert.That(deleteState).IsEqualTo(EntityState.Deleted);
        await Assert.That(any).IsFalse();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AddAndDeleteRejectNullEntityWhateverTheLogLevel(bool traceEnabled)
    {
        // Arrange
        await using TestContext context = CreateContext();
        RecordingLogger<DataRepository<Item, int>> logger = new(traceEnabled);
        DataRepository<Item, int> repository = new(context, logger);

        // Act
        ArgumentNullException? addError = await Assert.That(() => repository.Add(null!)).Throws<ArgumentNullException>();
        ArgumentNullException? deleteError = await Assert.That(() => repository.Delete(null!)).Throws<ArgumentNullException>();

        // Assert
        await Assert.That(addError!.ParamName).IsEqualTo("entity");
        await Assert.That(deleteError!.ParamName).IsEqualTo("entity");
        await Assert.That(logger.Messages.Count).IsEqualTo(0);
    }

    [Test]
    public async Task TraceLoggingRecordsEntityIdsForWrites()
    {
        // Arrange
        await using TestContext context = CreateContext();
        RecordingLogger<DataRepository<Item, int>> logger = new(true);
        DataRepository<Item, int> repository = new(context, logger);
        Item item = new() { Id = 7, Value = 10 };

        // Act
        repository.Add(item);
        await context.SaveChangesAsync();
        await repository.FindAsync(7);
        repository.Delete(item);

        // Assert
        await Assert.That(logger.Messages).Contains("Adding entity id 7");
        await Assert.That(logger.Messages).Contains("Finding entity id 7");
        await Assert.That(logger.Messages).Contains("Deleting entity id 7");
    }

    [Test]
    public async Task DisabledTraceLoggingRecordsNothing()
    {
        // Arrange
        await using TestContext context = CreateContext();
        RecordingLogger<DataRepository<Item, int>> logger = new(false);
        DataRepository<Item, int> repository = new(context, logger);

        // Act
        repository.Add(new Item { Id = 1, Value = 10 });
        await context.SaveChangesAsync();
        await repository.ToListAsync();

        // Assert
        await Assert.That(logger.Messages.Count).IsEqualTo(0);
    }

    [Test]
    public async Task DeleteDetachedEntityRemovesItWhenSaved()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.Add(new Item { Id = 1, Value = 10 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        ReadDataRepository<Item, int> reader = new(context);
        DataRepository<Item, int> repository = new(context);
        Item detached = await reader.SingleAsync();

        // Act
        repository.Delete(detached);
        EntityState deleteState = context.Entry(detached).State;
        await context.SaveChangesAsync();
        bool any = await reader.AnyAsync();

        // Assert
        await Assert.That(deleteState).IsEqualTo(EntityState.Deleted);
        await Assert.That(any).IsFalse();
    }

    [Test]
    public async Task DeleteDetachedCopyThrowsWhenAnotherInstanceIsTracked()
    {
        // Arrange
        await using TestContext context = CreateContext();
        context.Add(new Item { Id = 1, Value = 10 });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        DataRepository<Item, int> repository = new(context);
        Item tracked = await repository.SingleAsync();
        Item copy = new() { Id = tracked.Id, Value = tracked.Value };

        // Act and assert
        await Assert.That(() => repository.Delete(copy)).Throws<InvalidOperationException>();
        await Assert.That(context.Entry(tracked).State).IsEqualTo(EntityState.Unchanged);
    }

    [Test]
    public async Task RegistersRepositoriesAsScopedServices()
    {
        // Arrange
        ServiceCollection services = new();

        // Act
        IServiceCollection returnedServices = services.AddDataRepositories();
        services.AddScoped<IDataContext>(_ => CreateContext());
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        IReadDataRepository<Item, int> read = scope.ServiceProvider.GetRequiredService<IReadDataRepository<Item, int>>();
        IDataRepository<Item, int> write = scope.ServiceProvider.GetRequiredService<IDataRepository<Item, int>>();
        IReadDataRepository<Item, int> sameScopeRead = scope.ServiceProvider.GetRequiredService<IReadDataRepository<Item, int>>();
        using IServiceScope otherScope = provider.CreateScope();
        IReadDataRepository<Item, int> otherScopeRead = otherScope.ServiceProvider.GetRequiredService<IReadDataRepository<Item, int>>();

        // Assert
        await Assert.That(ReferenceEquals(services, returnedServices)).IsTrue();
        await Assert.That(read).IsTypeOf<ReadDataRepository<Item, int>>();
        await Assert.That(write).IsTypeOf<DataRepository<Item, int>>();
        await Assert.That(ReferenceEquals(read, sameScopeRead)).IsTrue();
        await Assert.That(ReferenceEquals(read, otherScopeRead)).IsFalse();
    }

    [Test]
    public async Task AddDataRepositoriesTwiceRegistersEachRepositoryOnce()
    {
        // Arrange
        ServiceCollection services = new();

        // Act
        services.AddDataRepositories();
        services.AddDataRepositories();
        int writeRegistrations = services.Count(descriptor => descriptor.ServiceType == typeof(IDataRepository<,>));
        int readRegistrations = services.Count(descriptor => descriptor.ServiceType == typeof(IReadDataRepository<,>));

        // Assert
        await Assert.That(writeRegistrations).IsEqualTo(1);
        await Assert.That(readRegistrations).IsEqualTo(1);
    }

    [Test]
    public async Task AddDataRepositoriesKeepsExistingRegistrations()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddScoped(typeof(IReadDataRepository<,>), typeof(CustomReadRepository<,>));
        services.AddScoped<IDataContext>(_ => CreateContext());

        // Act
        services.AddDataRepositories();
        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        IReadDataRepository<Item, int> read = scope.ServiceProvider.GetRequiredService<IReadDataRepository<Item, int>>();
        IDataRepository<Item, int> write = scope.ServiceProvider.GetRequiredService<IDataRepository<Item, int>>();

        // Assert
        await Assert.That(read).IsTypeOf<CustomReadRepository<Item, int>>();
        await Assert.That(write).IsTypeOf<DataRepository<Item, int>>();
    }

    [Test]
    public async Task AddDataRepositoriesRejectsNullServices()
    {
        // Act
        ArgumentNullException? error = await Assert.That(() => ServicesExtension.AddDataRepositories(null!)).Throws<ArgumentNullException>();

        // Assert
        await Assert.That(error!.ParamName).IsEqualTo("services");
    }

    public sealed class Item : IEntity<int>
    {
        public int Id { get; set; }
        public int Value { get; set; }
        public long Total { get; set; }
        public float Weight { get; set; }
        public double Ratio { get; set; }
        public decimal Price { get; set; }
        public int? Optional { get; set; }
        public decimal? OptionalPrice { get; set; }
    }

    private sealed class TestContext(DbContextOptions<TestContext> options) : DataContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Item>();
    }

    private sealed class CustomReadRepository<TEntity, TKey>(IDataContext dataContext)
        : ReadDataRepository<TEntity, TKey>(dataContext)
        where TEntity : class, IEntity<TKey>
    {
    }

    private sealed class RecordingLogger<TCategory>(bool traceEnabled) : ILogger<TCategory>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => traceEnabled || logLevel > LogLevel.Trace;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Messages.Add(formatter(state, exception));
            }
        }
    }
}
