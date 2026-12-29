using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Data;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloneUZ.Api.Controllers;

[ApiController]
[Route("api/price")]
public sealed class PriceController(IPriceService service):ControllerBase
{
    [HttpGet("wagons/{draftId:guid}")]
    public async Task<IActionResult> GetWagonPrice([FromRoute] Guid draftId)
    {
        var result = await service.GetWagonsPrices(draftId);
        if (result == null) return NotFound("not found");
        return Ok(result);
    }

    [HttpGet("{draftId:guid}")]
    public async Task<IActionResult> GetPrice([FromRoute] Guid draftId)
    {
        var result = await service.GetPriceFromRedis(draftId);
        if (result == null) return NotFound("not found");
        return Ok(result);
    }
    [HttpPost("selected-wagon")]
    public async Task<IActionResult> SelectWagon([FromBody] SelectedWagonPrice request,CancellationToken ct)
    {
        var result = await service.PlusWagonsPrice(request.DraftId,request.TripId,request.WagonNumber,ct);
        if (result==0)return NotFound("not found");
        return Ok(result);
    }
    [HttpPost("cansel-wagon")]
    public async Task<IActionResult> CanselWagon([FromBody] SelectedWagonPrice request,CancellationToken ct)
    {
        var result = await service.MinusWagonsPrice(request.DraftId,request.TripId,request.WagonNumber,ct);
        if (result==null)return NotFound("not found");
        return Ok(result.Value);
    }
}