using MediatR;

namespace Shop.Application.Identity;

/// <summary>11 §6: GET /settings/public. Anonymous, and the only place the brand scale leaves the server.</summary>
public sealed record GetPublicSettingsQuery : IRequest<PublicSettings>;

public sealed record GetAdminSettingsQuery : IRequest<AdminSettings>;
