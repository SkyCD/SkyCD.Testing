using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Services;

namespace SkyCD.Testing;

/// <summary>Catalog repository fixture for testing plugins without a host database.</summary>
public sealed class InMemoryCatalogRepository : ICatalogRepository
{
    private IReadOnlyList<CatalogRecord> records;
    private bool disposed;

    public InMemoryCatalogRepository(IEnumerable<CatalogRecord>? records = null)
    {
        Id = Guid.NewGuid().ToString("N");
        this.records = records?.ToArray() ?? [];
    }

    public string Id { get; }

    public IQueryable<CatalogRecord> QueryDocuments()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return new AsyncQuery<CatalogRecord>(records.AsQueryable());
    }

    public async Task ReplaceDocumentsAsync(IAsyncEnumerable<CatalogRecord> documents, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        records = await documents.ToArrayAsync(cancellationToken);
    }

    public Task UpsertAsync(ICatalogMediaToken token, CatalogRecord record, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The in-memory fixture has no live source registrations.");

    public Task DeleteAsync(ICatalogMediaToken token, string sourceRecordId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The in-memory fixture has no live source registrations.");

    public void Dispose() => disposed = true;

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
