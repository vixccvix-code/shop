using System.Text.Json;
using Npgsql;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// BR-6 requires the SQL function and the C# normalizer to be the same algorithm, so this runs the
/// shared vectors through normalize_ar() in a real database. The C# side is checked by
/// Shop.Domain.Tests.ArabicNormalizerTests against the same file.
/// </summary>
public sealed class ArabicNormalizationSqlTests
{
    public sealed record Vector(string Input, string Expected, string Why);

    public static IReadOnlyList<Vector> Vectors { get; } =
        JsonSerializer.Deserialize<List<Vector>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "testdata", "arabic-normalization-vectors.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
        ?? [];

    public static TheoryData<Vector> AllVectors()
    {
        var data = new TheoryData<Vector>();
        foreach (var vector in Vectors)
        {
            data.Add(vector);
        }

        return data;
    }

    [Fact]
    public void The_vectors_file_is_not_empty()
    {
        Assert.NotEmpty(Vectors);
    }

    [Theory]
    [MemberData(nameof(AllVectors))]
    public async Task The_sql_function_matches_the_shared_vector(Vector vector)
    {
        await using var connection = new NpgsqlConnection(ShopApiFactory.ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand("SELECT normalize_ar(@input)", connection);
        command.Parameters.AddWithValue("input", vector.Input);

        var normalized = (string?)await command.ExecuteScalarAsync();

        Assert.Equal(vector.Expected, normalized);
    }
}
