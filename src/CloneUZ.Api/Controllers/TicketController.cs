using System.Security.Claims;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloneUZ.Api.Controllers;
[ApiController]
[Route("api/tickets")]
public sealed class TicketController(ITicketService service):ControllerBase
{
    [HttpPost("create/{ticketId}")]
    public async Task<IActionResult> CreateTicket([FromRoute]  Guid ticketId,CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var result = await service.MakeTickets(ticketId, userId, ct);
        if (result == null) return NotFound("Bad Id or Time was gone");
        return Ok(result);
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
    [HttpGet("ticket/{ticketId}")]
    public async Task<IActionResult> Ticket([FromRoute]Guid ticketId,CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var ticket = await service.GetTicket(ticketId, userId, ct);
        if (ticket == null) return BadRequest("Bad Id or Time was gone");
        return Ok(ticket);
    }
}