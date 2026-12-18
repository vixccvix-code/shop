using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Dashboard;

namespace Shop.Api.Controllers;

/// <summary>08's dashboard section: six reads, all of them aggregates over orders and products.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin/dashboard")]
[Authorize(Policy = "orders.read")]
public sealed class AdminDashboardController(ISender sender) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummary>> Summary(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new DashboardSummaryQuery(), cancellationToken));

    [HttpGet("sales")]
    public async Task<ActionResult<IReadOnlyList<SalesPoint>>> Sales([FromQuery] string range = "7d", CancellationToken cancellationToken = default) =>
        Ok(await sender.Send(new DashboardSalesQuery(range), cancellationToken));

    [HttpGet("order-status")]
    public async Task<ActionResult<IReadOnlyList<StatusSlice>>> OrderStatus(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new DashboardOrderStatusQuery(), cancellationToken));

    [HttpGet("top-products")]
    public async Task<ActionResult<IReadOnlyList<TopProduct>>> TopProducts(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new DashboardTopProductsQuery(), cancellationToken));

    [HttpGet("recent-orders")]
    public async Task<ActionResult<IReadOnlyList<RecentOrder>>> RecentOrders(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new DashboardRecentOrdersQuery(), cancellationToken));

    [HttpGet("insights")]
    public async Task<ActionResult<IReadOnlyList<Insight>>> Insights(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new DashboardInsightsQuery(), cancellationToken));
}
