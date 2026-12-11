using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloneUZ.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class FindTicketsController:ControllerBase
{
    private readonly ITrainRunService  _service;
    public FindTicketsController(ITrainRunService service)
    {
        _service = service;
    }
    [HttpPost ("/search")]
    public async Task<IActionResult> FindTickets( [FromBody] FindTicket request)
    {
        if (request == null) return BadRequest("bad info from client");
        return Ok( await _service.FindTickets(request));
    }
}