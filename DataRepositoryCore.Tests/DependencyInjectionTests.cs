namespace DataRepositoryCore;

using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

public class DependencyInjectionTests
{
    [Test]
    public async Task AddDbContextSharesScopedContextWithBothRepositories()
    {
        // Arrange
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        ContextRecorder recorder = new();
        ServiceCollection services = new();
        services.AddDbContext<IDataContext, RegistrationContext>(options =>
            options.UseSqlite(connection).AddInterceptors(recorder));
        services.AddDataRepositories();
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        IDataContext context = scope.ServiceProvider.GetRequiredService<IDataContext>();
        IReadDataRepository<Item, int> read = scope.ServiceProvider.GetRequiredService<IReadDataRepository<Item, int>>();
        IDataRepository<Item, int> write = scope.ServiceProvider.GetRequiredService<IDataRepository<Item, int>>();
        await context.Database.EnsureCreatedAsync();
        write.Add(new Item { Id = 1, Value = 42 });
        await context.SaveChangesAsync();
        recorder.Contexts.Clear();

        // Act
        Item readItem = await read.SingleAsync();
        Item writeItem = await write.SingleAsync();
        await using AsyncServiceScope otherScope = provider.CreateAsyncScope();
        IDataContext otherContext = otherScope.ServiceProvider.GetRequiredService<IDataContext>();

        // Assert
        await Assert.That(readItem.Value).IsEqualTo(42);
        await Assert.That(writeItem.Value).IsEqualTo(42);
        await Assert.That(recorder.Contexts.Count).IsEqualTo(2);
        await Assert.That(ReferenceEquals(recorder.Contexts[0], context)).IsTrue();
        await Assert.That(ReferenceEquals(recorder.Contexts[1], context)).IsTrue();
        await Assert.That(ReferenceEquals(context, otherContext)).IsFalse();
    }

    [Test]
    public async Task GenericRegistrationSharesConcreteContextWithRepositories()
    {
        // Arrange
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        ServiceCollection services = new();
        services.AddDbContext<RegistrationContext>(options => options.UseSqlite(connection));
        services.AddDataRepositories<RegistrationContext>();
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        RegistrationContext concrete = scope.ServiceProvider.GetRequiredService<RegistrationContext>();
        IDataContext context = scope.ServiceProvider.GetRequiredService<IDataContext>();
        IDataRepository<Item, int> write = scope.ServiceProvider.GetRequiredService<IDataRepository<Item, int>>();
        await concrete.Database.EnsureCreatedAsync();

        // Act
        write.Add(new Item { Id = 1, Value = 42 });
        int saved = await concrete.SaveChangesAsync();
        await using AsyncServiceScope otherScope = provider.CreateAsyncScope();
        IReadDataRepository<Item, int> otherRead = otherScope.ServiceProvider.GetRequiredService<IReadDataRepository<Item, int>>();
        Item persisted = await otherRead.SingleAsync();
        IDataContext otherContext = otherScope.ServiceProvider.GetRequiredService<IDataContext>();

        // Assert
        await Assert.That(ReferenceEquals(concrete, context)).IsTrue();
        await Assert.That(saved).IsEqualTo(1);
        await Assert.That(persisted.Value).IsEqualTo(42);
        await Assert.That(ReferenceEquals(context, otherContext)).IsFalse();
    }

    [Test]
    public async Task ServiceTypeRegistrationAlsoResolvesConcreteContextToSameInstance()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddDbContext<IDataContext, RegistrationContext>(options =>
            options.UseSqlite("Data Source=:memory:"));
        services.AddDataRepositories();
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();

        // Act
        IDataContext context = scope.ServiceProvider.GetRequiredService<IDataContext>();
        RegistrationContext concrete = scope.ServiceProvider.GetRequiredService<RegistrationContext>();

        // Assert
        await Assert.That(ReferenceEquals(context, concrete)).IsTrue();
    }

    [Test]
    public async Task GenericRegistrationKeepsExistingDataContextRegistration()
    {
        // Arrange
        ServiceCollection services = new();
        services.AddDbContext<RegistrationContext>(options => options.UseSqlite("Data Source=:memory:"));
        services.AddScoped<IDataContext>(provider => provider.GetRequiredService<RegistrationContext>());
        ServiceDescriptor existing = services.Single(descriptor => descriptor.ServiceType == typeof(IDataContext));

        // Act
        services.AddDataRepositories<RegistrationContext>();
        ServiceDescriptor[] registrations = services.Where(descriptor => descriptor.ServiceType == typeof(IDataContext)).ToArray();

        // Assert
        await Assert.That(registrations.Length).IsEqualTo(1);
        await Assert.That(ReferenceEquals(registrations[0], existing)).IsTrue();
    }

    private sealed class ContextRecorder : DbCommandInterceptor
    {
        public List<DbContext?> Contexts { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Contexts.Add(eventData.Context);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    public sealed class Item : IEntity<int>
    {
        public int Id { get; set; }
        public int Value { get; set; }
    }

    public sealed class RegistrationContext(DbContextOptions<RegistrationContext> options) : DataContext(options)
    {
        public DbSet<Item> Items => Set<Item>();
    }
}
