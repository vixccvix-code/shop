using Xunit;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// The hundred-order race fires a hundred requests at once, and it is measuring the stock rule rather than the
/// box's capacity. Run beside forty other test classes it competes for the connection pool and fails in the
/// full suite while passing alone — a red result that says nothing about stock. This collection makes it run
/// on its own.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConcurrencyCollection
{
    public const string Name = "concurrency";
}
