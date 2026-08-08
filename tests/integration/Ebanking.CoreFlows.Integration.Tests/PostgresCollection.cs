using Ebanking.Testing;

namespace Ebanking.CoreFlows.Integration.Tests;

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
