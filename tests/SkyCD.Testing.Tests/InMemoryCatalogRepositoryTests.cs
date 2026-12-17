using System.Linq;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Extensions;
using Xunit;

namespace SkyCD.Testing.Tests;

public sealed class InMemoryCatalogRepositoryTests
{
    [Fact]
    public async Task QueriesAndReplacesFixtureRecords()
    {
        using var repository = new InMemoryCatalogRepository([
            new CatalogRecord("a", "First", CatalogRecordKind.File) { Size = 1 },
            new CatalogRecord("b", "Second", CatalogRecordKind.File) { Size = 2 }
        ]);
        var names = await repository.QueryDocuments().Where(record => record.Size > 1).Select(record => record.Name).ToListAsync();
        Assert.Equal(["Second"], names);
        await repository.ReplaceDocumentsAsync(new[] { new CatalogRecord("c", "Replacement", CatalogRecordKind.File) }.ToAsyncEnumerable());
        Assert.Single(repository.QueryDocuments());
    }
}
