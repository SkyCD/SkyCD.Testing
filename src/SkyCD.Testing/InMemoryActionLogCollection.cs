using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using SkyCD.SDK.Collections;
using SkyCD.SDK.Models;

namespace SkyCD.Testing;

public sealed class InMemoryActionLogCollection : IActionLogCollection
{
    private readonly List<IActionLogItem> entries = new();

    public event EventHandler<IActionLogItem>? Changed;

    public void Append(IActionLogItem entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        entries.Add(entry);
        Changed?.Invoke(this, entry);
    }

    public IActionLogItem? FindById(string id) => entries.SingleOrDefault(entry => entry.Id == id);
    public Type ElementType => typeof(IActionLogItem);
    public Expression Expression => entries.AsQueryable().Expression;
    public IQueryProvider Provider => entries.AsQueryable().Provider;
    public IEnumerator<IActionLogItem> GetEnumerator() => entries.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
