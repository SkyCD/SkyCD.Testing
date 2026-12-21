using System.Linq;
using System.Threading.Tasks;
using SkyCD.SDK.Database.Catalog.Queries;
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.SDK.Database.Catalog.Properties;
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
        await repository.Items.ReplaceAsync(new[] { new CatalogItem("c", "Replacement", CatalogItemKind.File) }.ToAsyncEnumerable());
        Assert.Single(repository.Items);
        await repository.SaveAsync();
        Assert.Equal("fixture", repository.Properties["note"]);
    }
}
