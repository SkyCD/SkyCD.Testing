using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Database.Catalog;

namespace SkyCD.Testing;

/// <summary>Provides a catalog and records requests to select its entries.</summary>
public sealed class RecordingCatalogCollection(ICatalog active) : ICatalogCollection
{
    private readonly List<string> selections = [];
    private readonly IQueryable<ICatalog> catalogs = new[] { active }.AsQueryable();

    public ICatalog Active => active;
    public IReadOnlyList<string> Selections => selections;
    public Type ElementType => catalogs.ElementType;
    public Expression Expression => catalogs.Expression;
    public IQueryProvider Provider => catalogs.Provider;

    public event EventHandler<ICatalog>? Changed
    {
        add { }
        remove { }
    }

    public ICatalog? FindById(string id) => active.Id == id ? active : null;
    public ICatalog CreateTemporary() => new InMemoryCatalogRepository();
    public IEnumerator<ICatalog> GetEnumerator() => catalogs.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public async Task<bool> SelectItemAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        selections.Add(id);
        return await active.Items.FindByIdAsync(id, cancellationToken) is not null;
    }
}
