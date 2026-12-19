using Xunit;

namespace NooksApi.Tests.Infrastructure;

[CollectionDefinition(Name)]
public class PostgresCollectionDefinition : ICollectionFixture<PostgisContainerFixture>
{
    public const string Name = "Postgres";
}
