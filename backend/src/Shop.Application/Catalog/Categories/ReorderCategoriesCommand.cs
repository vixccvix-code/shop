using MediatR;

namespace Shop.Application.Catalog.Categories;

public sealed record CategoryPosition(Guid Id, Guid? ParentId, int SortOrder);

/// <summary>08: PUT /admin/categories/reorder, the drag-and-drop tree save.</summary>
public sealed record ReorderCategoriesCommand(IReadOnlyList<CategoryPosition> Positions) : IRequest<bool>;
