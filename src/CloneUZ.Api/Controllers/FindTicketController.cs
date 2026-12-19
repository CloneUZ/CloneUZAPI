using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloneUZ.Api.Controllers;

[ApiController]
[Route("api/ticket")]
public class FindTicketsController:ControllerBase
{
    private readonly ITrainRunService  _service;
    private readonly ITicketDraftLockService _lockService;
    public FindTicketsController(ITrainRunService service,ITicketDraftLockService lockService)
    {
        _service = service;
        _lockService = lockService;
    }
    [HttpPost ("search")]
    public async Task<IActionResult> FindTickets( [FromBody] FindTicket request)
    {
        if (request == null) return BadRequest("bad info from client");
        return Ok( await _service.FindTickets(request));
    }

    [HttpGet("get/draft/{druftId:guid}")]
    public async Task<IActionResult> GetDruft([FromRoute] Guid druftId)
    {
        if (druftId == Guid.Empty) return BadRequest("We got bad Id");
        var result = await _lockService.GetTicketDraft(druftId);
        if (result == null) return NotFound("draft not found");
        return Ok(result);
    }
}