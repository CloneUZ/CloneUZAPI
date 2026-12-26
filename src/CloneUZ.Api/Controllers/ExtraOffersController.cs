using System.Security.Claims;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloneUZ.Api.Controllers;

[ApiController]
[Route("api/offers")]
public class ExtraOffersController(IOffersService service):ControllerBase
{
    [HttpPost("select")]
    public async Task<IActionResult> SelectOffer([FromBody] OfferRequest request,CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var result = await service.SelectOffer((List<Guid>)request.tripIds, request.offerId,request.draftId, userId, ct);
        if (result == 0)return BadRequest("Wrong offer");
        return Ok(result);
    }
    [HttpPost("cansel")]
    public async Task<IActionResult> CanselOffer([FromBody] OfferRequest request,CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var result =
            await service.CancelOffer((List<Guid>)request.tripIds, request.offerId, request.draftId, userId, ct);
        if (result == 0)return BadRequest("Wrong offer");
        return Ok(result);
    }

    [HttpGet("all-variants")]
    public async Task<IActionResult> GetAllVariants(CancellationToken ct)
    {
        return Ok(await service.GetAllDefaultOffers(ct));
    }

    [HttpDelete("all-user-not-bought")]
    public async Task<IActionResult> DeleteAllUserNotBoughtOffers(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        if (!await service.DeleteUsersOffersNotBought(userId, ct))return BadRequest("Wrong offer");
        return Ok("success");
    }
}