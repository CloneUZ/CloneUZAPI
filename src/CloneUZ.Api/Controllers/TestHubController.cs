using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloneUZ.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class TestHubController:ControllerBase
{
    private readonly ITicketDraftLockService  _service;
    public TestHubController(ITicketDraftLockService service)
    {
        _service = service;
    }
    [HttpPost ("/deleteredis")]
    public async Task<IActionResult> FindTickets( [FromBody] TicketsAnswer ticket)
    {
        if (ticket== null || ticket.CustomTicketId == Guid.Empty) return BadRequest("bad info from client");
        return Ok( await _service.DeleteTicket(ticket));
    }
}