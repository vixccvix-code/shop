using MediatR;

namespace Shop.Application.Catalog.Products.Import;

/// <summary>Runs one queued job. The background worker sends this; nothing else should.</summary>
public sealed record ProcessProductImportCommand(Guid JobId) : IRequest<bool>;
