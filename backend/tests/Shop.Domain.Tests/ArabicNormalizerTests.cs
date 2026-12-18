using System.Text.Json;
using Shop.Domain.Catalog;
using Shop.Domain.Common;

namespace Shop.Domain.Tests;

/// <summary>
/// BR-6: the C# normalizer and the SQL normalize_ar() function must agree, so both read the same
/// vectors from tests/testdata/arabic-normalization-vectors.json.
/// </summary>
public sealed class ArabicNormalizerTests
{
    public sealed record Vector(string Input, string Expected, string Why);

    public static IReadOnlyList<Vector> Vectors { get; } = Load();

    private static IReadOnlyList<Vector> Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "testdata", "arabic-normalization-vectors.json");
        var json = File.ReadAllText(path);

        return JsonSerializer.Deserialize<List<Vector>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"The normalization vectors at {path} could not be read.");
    }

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
    public void The_normalizer_matches_the_shared_vector(Vector vector)
    {
        Assert.Equal(vector.Expected, ArabicNormalizer.Normalize(vector.Input));
    }

    [Fact]
    public void Search_text_joins_the_parts_and_normalizes_them()
    {
        var searchText = ProductSearchText.Build("تي شيرت قطن", "Cotton Tee", "زارا", "SKU-1");

        Assert.Equal("تي شيرت قطن cotton tee زارا sku-1", searchText);
    }

    [Fact]
    public void Search_text_skips_the_parts_that_are_missing()
    {
        Assert.Equal("تي شيرت sku-1", ProductSearchText.Build("تي شيرت", null, null, "SKU-1"));
    }
}
