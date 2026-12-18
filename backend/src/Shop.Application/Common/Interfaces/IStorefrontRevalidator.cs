namespace Shop.Application.Common.Interfaces;

/// <summary>11 §5.3: on save the API asks the storefront to revalidate the settings tag.</summary>
public interface IStorefrontRevalidator
{
    Task RevalidateSettingsAsync(CancellationToken cancellationToken);
}
