using System.Security.Claims;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloneUZ.Api.Controllers;
[ApiController]
[Route("api/tickets")]
public sealed class TicketController(ITicketService service):ControllerBase
{
    [HttpPost("buy/{ticketId}")]
    public async Task<IActionResult> BuyTicket([FromRoute]  Guid ticketId,CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        return Ok(await service.BuyTickets(ticketId, userId,ct));
    }

    [HttpGet("asPDF/{ticketId}")]
    public async Task<IActionResult> TicketPdf([FromRoute]Guid ticketId, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var bytes = await service.GetTicketPdf(ticketId, userId, ct);
        return File(bytes, "application/pdf", $"ticket{ticketId}.pdf");
    }

    [HttpGet("user-have")]
    public async Task<IActionResult> UserHaveTicket(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        return Ok(await service.GetAllTicketsUserId(userId, ct));
    }

    [HttpGet("druft/{druftId}")]
    public async Task<IActionResult> TicketDruft([FromRoute]Guid druftId)
    {
        var druft = await service.GetTicketDruft(druftId);
        if (druft == null) return BadRequest("Bad Id or Time was gone");
        return Ok(druft);
    }
}