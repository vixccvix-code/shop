using System.Text.Json;
using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Settings;

public sealed record ContactSettings(string? Phone, string? WhatsApp, string? Email, string? Address, string? WorkingHours);

public sealed record GetContactSettingsQuery : IRequest<ContactSettings>;

public sealed record UpdateContactSettingsCommand(ContactSettings Settings) : IRequest<ContactSettings>;

public sealed class GetContactSettingsQueryHandler(IStoreSettingsStore settings)
    : IRequestHandler<GetContactSettingsQuery, ContactSettings>
{
    public const string Key = "contact";

    public async Task<ContactSettings> Handle(GetContactSettingsQuery request, CancellationToken cancellationToken)
    {
        var raw = await settings.ReadAsync(Key, cancellationToken);

        if (string.IsNullOrWhiteSpace(raw))
        {
            return new ContactSettings(null, null, null, null, null);
        }

        try
        {
            return JsonSerializer.Deserialize<ContactSettings>(raw, Options) ?? new ContactSettings(null, null, null, null, null);
        }
        catch (JsonException)
        {
            // A value someone wrote by hand and broke is treated as absent rather than as a 500.
            return new ContactSettings(null, null, null, null, null);
        }
    }

    internal static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}

public sealed class UpdateContactSettingsCommandHandler(IStoreSettingsStore settings)
    : IRequestHandler<UpdateContactSettingsCommand, ContactSettings>
{
    public async Task<ContactSettings> Handle(UpdateContactSettingsCommand request, CancellationToken cancellationToken)
    {
        var cleaned = new ContactSettings(
            Clean(request.Settings.Phone),
            Clean(request.Settings.WhatsApp),
            Clean(request.Settings.Email),
            Clean(request.Settings.Address),
            Clean(request.Settings.WorkingHours));

        await settings.WriteAsync(GetContactSettingsQueryHandler.Key, JsonSerializer.Serialize(cleaned, GetContactSettingsQueryHandler.Options), cancellationToken);

        return cleaned;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
