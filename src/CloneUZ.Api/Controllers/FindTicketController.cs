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
    private readonly IStationService _stationService;
    public FindTicketsController(ITrainRunService service,ITicketDraftLockService lockService,IStationService stationService)
    {
        _service = service;
        _lockService = lockService;
        _stationService = stationService;
    }
    [HttpPost ("search")]
    public async Task<IActionResult> FindTickets( [FromBody] FindTicket request)
    {
        if (request == null) return BadRequest("bad info from client");
        return Ok( await _service.FindTickets(request));
    }

    [HttpGet("/stations")]
    public async Task<IActionResult> FindStations([FromQuery] string? name, [FromQuery] string? city,[FromQuery] int? code)
    {
       var result =await _stationService.GetStations(name, city, code);
       if (result.Count == 0) return NotFound("not found");
        return Ok(result);
    }
}