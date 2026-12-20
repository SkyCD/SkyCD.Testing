using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SkyCD.SDK.Extensions;
using SkyCD.SDK.Models;
using SkyCD.SDK.Properties;
using Xunit;

namespace SkyCD.Testing.Tests;

public sealed class InMemoryCatalogRepositoryTests
{
    [Fact]
    public async Task QueriesReplacesAndSavesFixtureRecords()
    {
        var properties = new PropertiesCollection { ["note"] = "fixture" };
        using var repository = new InMemoryCatalogRepository([
            new CatalogItem("a", "First", CatalogItemKind.File) { Size = 1 },
            new CatalogItem("b", "Second", CatalogItemKind.File) { Size = 2 }
        ], properties);
        var names = await repository.Items.Where(record => record.Size > 1).Select(record => record.Name).ToListAsync();
        Assert.Equal(["Second"], names);
        var actions = new List<IActionLogItem>();
        repository.ActionLog.Changed += (_, action) => actions.Add(action);
        await repository.Items.ReplaceAsync(new[] { new CatalogItem("c", "Replacement", CatalogItemKind.File) }.ToAsyncEnumerable());
        Assert.Equal(3, actions.Count);
        Assert.Equal(3, repository.ActionLog.Count);
        Assert.Single(repository.ActionLog.Where(action => action.ItemId == "c" &&
            action.Operation == ActionLogOperation.Created));
        Assert.Equal(2, repository.ActionLog.Count(action => action.Operation == ActionLogOperation.Deleted));
        Assert.Single(repository.Items);
        await repository.SaveAsync();
        Assert.Equal("fixture", repository.Properties["note"]);
    }
}
