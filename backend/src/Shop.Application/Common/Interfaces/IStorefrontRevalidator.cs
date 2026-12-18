namespace Shop.Application.Common.Interfaces;

/// <summary>11 §5.3: on publish the API asks the storefront to revalidate the tags that changed.</summary>
public interface IStorefrontRevalidator
{
    Task RevalidateAsync(IReadOnlyList<string> tags, CancellationToken cancellationToken);
}
