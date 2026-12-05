using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DataRepositoryCore;

// This consumer references only DataRepositoryCore.Abstractions. It must compile without EF Core,
// using includes, query composition, projections and writes through the repository interfaces.
Console.WriteLine("Abstractions-only consumer compiled.");

public static class OrderQueries
{
    public static Task<Order?> FindWithLinesAsync(IReadDataRepository<Order, int> orders, int id, CancellationToken cancellationToken) =>
        orders.Include(order => order.Customer)
            .Include(order => order.Lines)
                .ThenInclude(line => line.Product)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

    public static Task<List<string>> PageCustomerNamesAsync(IReadDataRepository<Order, int> orders, CancellationToken cancellationToken) =>
        orders.Query()
            .Where(order => order.Lines.Count > 0)
            .OrderBy(order => order.Id)
            .Skip(10)
            .Take(10)
            .Select(order => order.Customer!.Name)
            .ToListAsync(cancellationToken);

    public static ValueTask<Order?> FindForUpdateAsync(IDataRepository<Order, int> orders, int id, CancellationToken cancellationToken) =>
        orders.FindAsync(id, cancellationToken);

    public static void Replace(IDataRepository<Order, int> orders, Order oldOrder, Order newOrder)
    {
        orders.Delete(oldOrder);
        orders.Add(newOrder);
    }
}

public sealed class Order : IEntity<int>
{
    public int Id { get; set; }
    public Customer? Customer { get; set; }
    public List<OrderLine> Lines { get; set; } = [];
}

public sealed class Customer : IEntity<int>
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class OrderLine : IEntity<int>
{
    public int Id { get; set; }
    public Product? Product { get; set; }
}

public sealed class Product : IEntity<int>
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
