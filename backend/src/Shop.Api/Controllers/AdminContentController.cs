using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Content;

namespace Shop.Api.Controllers;

/// <summary>08 lines 122-150: banners, the homepage sections, publish and the menus.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/admin")]
public sealed class AdminContentController(ISender sender) : ControllerBase
{
    [HttpGet("banners")]
    [Authorize(Policy = "banners.write")]
    public async Task<ActionResult<IReadOnlyList<BannerView>>> Banners(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new AdminBannersQuery(), cancellationToken));

    [HttpGet("banners/{id:guid}")]
    [Authorize(Policy = "banners.write")]
    public async Task<ActionResult<BannerView>> Banner(Guid id, CancellationToken cancellationToken)
    {
        var banner = await sender.Send(new GetBannerQuery(id), cancellationToken);

        return banner is null ? NotFoundProblem("banner.not_found") : Ok(banner);
    }

    [HttpPost("banners")]
    [Authorize(Policy = "banners.write")]
    public async Task<ActionResult<BannerView>> CreateBanner([FromBody] BannerInput banner, CancellationToken cancellationToken)
    {
        var created = await sender.Send(new CreateBannerCommand(banner), cancellationToken);

        return created is null
            ? Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The banner needs a desktop image.",
                extensions: new Dictionary<string, object?> { ["code"] = "banner.image_required" })
            : CreatedAtAction(nameof(Banner), new { id = created.Id, version = "1.0" }, created);
    }

    [HttpPut("banners/{id:guid}")]
    [Authorize(Policy = "banners.write")]
    public async Task<ActionResult<BannerView>> UpdateBanner(Guid id, [FromBody] BannerInput banner, CancellationToken cancellationToken)
    {
        var updated = await sender.Send(new UpdateBannerCommand(id, banner), cancellationToken);

        return updated is null ? NotFoundProblem("banner.not_found") : Ok(updated);
    }

    [HttpDelete("banners/{id:guid}")]
    [Authorize(Policy = "banners.write")]
    public async Task<IActionResult> DeleteBanner(Guid id, CancellationToken cancellationToken) =>
        await sender.Send(new DeleteBannerCommand(id), cancellationToken)
            ? NoContent()
            : NotFoundProblem("banner.not_found");

    [HttpPost("banners/upload")]
    [Authorize(Policy = "banners.write")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadBanner(IFormFile desktop, IFormFile? mobile, CancellationToken cancellationToken)
    {
        // The endpoint's own ceiling is 6 MB so the body is not read in full; the image limit is 2 MB. A file
        // between the two used to be refused as "not an image", which is the wrong reason to give a person.
        const long imageLimit = 2 * 1024 * 1024;

        if (desktop.Length > imageLimit || (mobile is not null && mobile.Length > imageLimit))
        {
            return Problem(
                statusCode: StatusCodes.Status413PayloadTooLarge,
                title: "The image is too large.",
                extensions: new Dictionary<string, object?> { ["code"] = "banner.image_too_large" });
        }

        await using var desktopStream = desktop.OpenReadStream();
        await using var mobileStream = mobile?.OpenReadStream();

        var result = await sender.Send(
            new UploadBannerImageCommand(desktopStream, desktop.FileName, desktop.Length, mobileStream, mobile?.FileName, mobile?.Length ?? 0),
            cancellationToken);

        return result is null
            ? Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "The image was refused.",
                extensions: new Dictionary<string, object?> { ["code"] = "banner.image_invalid" })
            : Ok(result);
    }

    [HttpGet("home/sections")]
    [Authorize(Policy = "homepage.write")]
    public async Task<ActionResult<IReadOnlyList<SectionView>>> Sections(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new AdminHomeSectionsQuery(), cancellationToken));

    [HttpPost("home/sections")]
    [Authorize(Policy = "homepage.write")]
    public async Task<ActionResult<SectionView>> CreateSection([FromBody] SectionInput section, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new CreateSectionCommand(section), cancellationToken));

    [HttpPut("home/sections/{id:guid}")]
    [Authorize(Policy = "homepage.write")]
    public async Task<ActionResult<SectionView>> UpdateSection(Guid id, [FromBody] SectionInput section, CancellationToken cancellationToken)
    {
        var updated = await sender.Send(new UpdateSectionCommand(id, section), cancellationToken);

        return updated is null ? NotFoundProblem("section.not_found") : Ok(updated);
    }

    [HttpDelete("home/sections/{id:guid}")]
    [Authorize(Policy = "homepage.write")]
    public async Task<IActionResult> DeleteSection(Guid id, CancellationToken cancellationToken) =>
        await sender.Send(new DeleteSectionCommand(id), cancellationToken)
            ? NoContent()
            : NotFoundProblem("section.not_found");

    [HttpPut("home/sections/reorder")]
    [Authorize(Policy = "homepage.write")]
    public async Task<IActionResult> Reorder([FromBody] ContentReorderRequest request, CancellationToken cancellationToken) =>
        await sender.Send(new ReorderSectionsCommand(request.Ids), cancellationToken) ? NoContent() : BadRequest();

    [HttpPost("home/publish")]
    [Authorize(Policy = "homepage.write")]
    public async Task<IActionResult> Publish(CancellationToken cancellationToken) =>
        await sender.Send(new PublishHomeCommand(), cancellationToken) ? NoContent() : BadRequest();

    [HttpGet("home/preview")]
    [Authorize(Policy = "homepage.write")]
    public async Task<ActionResult<HomePage>> Preview(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetHomeQuery(IncludeHidden: true), cancellationToken));

    [HttpGet("menus/{code}")]
    [Authorize(Policy = "homepage.write")]
    public async Task<ActionResult<IReadOnlyList<MenuItemView>>> Menu(string code, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetMenuQuery(code), cancellationToken));

    [HttpPut("menus/{code}")]
    [Authorize(Policy = "homepage.write")]
    public async Task<IActionResult> SaveMenu(string code, [FromBody] MenuSaveRequest request, CancellationToken cancellationToken) =>
        await sender.Send(new SaveMenuCommand(code, request.Items), cancellationToken) ? NoContent() : BadRequest();

    private ObjectResult NotFoundProblem(string code) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Not found.",
            extensions: new Dictionary<string, object?> { ["code"] = code });
}

public sealed record ContentReorderRequest(IReadOnlyList<Guid> Ids);

public sealed record MenuSaveRequest(IReadOnlyList<MenuItemInput> Items);
