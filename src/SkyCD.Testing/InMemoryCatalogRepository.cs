using SkyCD.SDK.Capabilities.Sources;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Collections;
using SkyCD.SDK.Models;
using SkyCD.SDK.Properties;

namespace SkyCD.Testing;

/// <summary>Catalog fixture for testing plugins without a host database.</summary>
public sealed class InMemoryCatalogRepository : ICatalog, ICatalogItemsCollection
{
    private IQueryable<CatalogItem> query;
    private IReadOnlyList<CatalogItem> records;
    private bool disposed;

    public InMemoryCatalogRepository(IEnumerable<CatalogItem>? records = null, PropertiesCollection? properties = null)
    {
        Id = Guid.NewGuid().ToString("N");
        this.records = records?.ToArray() ?? [];
        query = CreateQuery();
        Properties = properties ?? new PropertiesCollection();
    }

    public string Id { get; }

    public ICatalogItemsCollection Items => this;

    private readonly InMemoryActionLogCollection actionLog = new();
    public IActionLogCollection ActionLog => actionLog;

    public event EventHandler<CatalogItem>? Changed;

    public PropertiesCollection Properties { get; }

    public Type ElementType => typeof(CatalogItem);

    public Expression Expression
    {
        get
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return query.Expression;
        }
    }

    public IQueryProvider Provider
    {
        get
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return query.Provider;
        }
    }

    public IEnumerator<CatalogItem> GetEnumerator()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return query.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public IAsyncEnumerator<CatalogItem> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return ((IAsyncEnumerable<CatalogItem>)query).GetAsyncEnumerator(cancellationToken);
    }

    public async Task ReplaceAsync(IAsyncEnumerable<CatalogItem> documents, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        var replacement = await documents.ToArrayAsync(cancellationToken);
        var previous = records.ToDictionary(item => item.Id);
        var next = replacement.ToDictionary(item => item.Id);
        var changes = replacement.Where(item => !previous.TryGetValue(item.Id, out var old) || old != item)
            .Concat(records.Where(item => !next.ContainsKey(item.Id))).ToArray();
        records = replacement;
        query = CreateQuery();
        foreach (var item in changes)
        {
            var operation = !next.ContainsKey(item.Id) ? ActionLogOperation.Deleted :
                previous.ContainsKey(item.Id) ? ActionLogOperation.Replaced : ActionLogOperation.Created;
            actionLog.Append(new ActionLogItem(Guid.NewGuid().ToString("N"), typeof(CatalogItem), item.Id,
                DateTime.UtcNow, null, operation, "items"));
            Changed?.Invoke(this, item);
        }
    }

    public Task SaveAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }



    public void Dispose() => disposed = true;

    private IQueryable<CatalogItem> CreateQuery() =>
        new AsyncQuery<CatalogItem>(records.AsQueryable());

    private sealed class AsyncQuery<T>(IQueryable<T> query) : IOrderedQueryable<T>, IAsyncEnumerable<T>
    {
        public Type ElementType => typeof(T);
        public Expression Expression => query.Expression;
        public IQueryProvider Provider => new AsyncProvider(query.Provider);
        public IEnumerator<T> GetEnumerator() => query.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
            query.AsEnumerable().ToAsyncEnumerable().GetAsyncEnumerator(cancellationToken);
    }

    private sealed class AsyncProvider(IQueryProvider source) : IQueryProvider
    {
        public IQueryable CreateQuery(Expression expression)
        {
            var query = source.CreateQuery(expression);
            return (IQueryable)Activator.CreateInstance(typeof(AsyncQuery<>).MakeGenericType(query.ElementType), query)!;
        }

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) =>
            new AsyncQuery<TElement>(source.CreateQuery<TElement>(expression));

        public object? Execute(Expression expression) => source.Execute(expression);
        public TResult Execute<TResult>(Expression expression) => source.Execute<TResult>(expression);
    }
}
