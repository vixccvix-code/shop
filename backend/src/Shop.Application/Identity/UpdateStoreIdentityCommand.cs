using MediatR;

namespace Shop.Application.Identity;

/// <summary>11 §6: PUT /admin/settings/identity. A colour that fails the gate is a 422, never a save.</summary>
public sealed record UpdateStoreIdentityCommand(UpdateStoreIdentityInput Identity) : IRequest<UpdateStoreIdentityResult>;

public sealed record PreviewStoreIdentityQuery(PreviewStoreIdentityInput Identity) : IRequest<PreviewStoreIdentityResult>;
