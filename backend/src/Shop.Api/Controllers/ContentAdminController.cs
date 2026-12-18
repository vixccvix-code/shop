using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Content.Admin;

namespace Shop.Api.Controllers;

/// <summary>T504: the static pages, the contact messages they produce, and the public contact form.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
public sealed class ContentAdminController(ISender sender) : ControllerBase
{
    [HttpGet("admin/pages")]
    [Authorize(Policy = "homepage.write")]
    public async Task<ActionResult<IReadOnlyList<AdminStaticPage>>> List(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new AdminStaticPagesQuery(), cancellationToken));

    [HttpGet("admin/pages/{slug}")]
    [Authorize(Policy = "homepage.write")]
    public async Task<ActionResult<AdminStaticPage>> Get(string slug, CancellationToken cancellationToken)
    {
        var page = await sender.Send(new AdminStaticPageQuery(slug), cancellationToken);

        return page is null ? NotFound() : Ok(page);
    }

    [HttpPost("admin/pages")]
    [Authorize(Policy = "homepage.write")]
    public async Task<IActionResult> Create([FromBody] StaticPageInput page, CancellationToken cancellationToken)
    {
        var created = await sender.Send(new CreateStaticPageCommand(page), cancellationToken);

        return created is null
            ? Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The page could not be created.",
                extensions: new Dictionary<string, object?> { ["code"] = "page.invalid_or_duplicate" })
            : Ok(created);
    }

    [HttpPut("admin/pages/{slug}")]
    [Authorize(Policy = "homepage.write")]
    public async Task<ActionResult<AdminStaticPage>> Update(string slug, [FromBody] StaticPageInput page, CancellationToken cancellationToken)
    {
        var updated = await sender.Send(new UpdateStaticPageCommand(slug, page), cancellationToken);

        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("admin/pages/{slug}")]
    [Authorize(Policy = "homepage.write")]
    public async Task<IActionResult> Delete(string slug, CancellationToken cancellationToken) =>
        await sender.Send(new DeleteStaticPageCommand(slug), cancellationToken) ? NoContent() : NotFound();

    [HttpGet("admin/contact-messages")]
    [Authorize(Policy = "settings.write")]
    public async Task<ActionResult<IReadOnlyList<ContactMessageView>>> Messages(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new ContactMessagesQuery(), cancellationToken));

    [HttpPatch("admin/contact-messages/{id:guid}/read")]
    [Authorize(Policy = "settings.write")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken) =>
        await sender.Send(new MarkContactMessageReadCommand(id), cancellationToken) ? NoContent() : NotFound();

    /// <summary>The footer's contact block, read by the storefront's own render.</summary>
    [HttpGet("settings/contact")]
    [AllowAnonymous]
    public async Task<ActionResult<Shop.Application.Settings.ContactSettings>> PublicContact(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new Shop.Application.Settings.GetContactSettingsQuery(), cancellationToken));

    [HttpGet("admin/settings/contact")]
    [Authorize(Policy = "settings.write")]
    public async Task<ActionResult<Shop.Application.Settings.ContactSettings>> Contact(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new Shop.Application.Settings.GetContactSettingsQuery(), cancellationToken));

    [HttpPut("admin/settings/contact")]
    [Authorize(Policy = "settings.write")]
    public async Task<ActionResult<Shop.Application.Settings.ContactSettings>> SaveContact(
        [FromBody] Shop.Application.Settings.ContactSettings contact,
        CancellationToken cancellationToken) =>
        Ok(await sender.Send(new Shop.Application.Settings.UpdateContactSettingsCommand(contact), cancellationToken));

    /// <summary>08 line 22: the shop's contact form, open to anyone and rate limited like the order endpoint.</summary>
    [HttpPost("contact")]
    [AllowAnonymous]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("contact")]
    public async Task<IActionResult> Submit([FromBody] ContactMessageBody body, CancellationToken cancellationToken)
    {
        var accepted = await sender.Send(new SubmitContactMessageCommand(body.Name, body.Phone, body.Email, body.Message), cancellationToken);

        return accepted
            ? Accepted()
            : Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The message needs a name and a message.",
                extensions: new Dictionary<string, object?> { ["code"] = "contact.incomplete" });
    }
}

public sealed record ContactMessageBody(string Name, string? Phone, string? Email, string Message);
