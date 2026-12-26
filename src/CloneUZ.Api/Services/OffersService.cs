using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;

namespace CloneUZ.Api.Services;

public interface IOffersService
{
    public Task<decimal> SelectOffer(List<Guid> tripIds, Guid offerId,Guid druftId, Guid userId, CancellationToken ct);
    public Task<decimal> CancelOffer(List<Guid> tripIds, Guid offerId,Guid druftId, Guid userId, CancellationToken ct);
    public Task<List<AdditionalOffers>> GetAllDefaultOffers(CancellationToken ct);
    public Task<bool> DeleteUsersOffersNotBought(Guid userId, CancellationToken ct);
}
public sealed class OffersService(IAdditionalOffersRepository offersRepository,IPriceService priceService):IOffersService
{
    public async Task<decimal> SelectOffer(List<Guid> tripIds,Guid offerId,Guid druftId, Guid userId, CancellationToken ct)
    {
        var defaultOffer = await offersRepository.GetDefaultOfferById(offerId, ct);
        if (defaultOffer == null) return 0;
        
        var tripSet = tripIds.ToHashSet();
        var addition = await offersRepository.GetOffersByUserId(userId,ct);
        addition = addition
            .Where(o => o.TripIds is { Count: > 0 } && o.TripIds.Any(tripId => tripSet.Contains(tripId)))
            .ToList();
        
        var offerChoosed = addition.FirstOrDefault(o=>o.ChoosedBy==userId&&o.OriginOfferId==offerId);
        if (offerChoosed != null) return 0;
        var offer = new AdditionalOffers()
        {
            Type = defaultOffer.Type,
            Price = defaultOffer.Price,
            ChoosedBy = userId,
            IsBought = false,
            TripIds = tripIds.ToList(),
            OriginOfferId = offerId
        };
        if(!await offersRepository.AddOffer(offer, ct))return 0;
        return await priceService.PlusOfferPrice(druftId,userId,offer);
    }

    public async Task<decimal> CancelOffer(List<Guid> tripIds,Guid offerId,Guid druftId, Guid userId, CancellationToken ct)
    {
        var defaultOffer = await offersRepository.GetDefaultOfferById(offerId, ct);
        if (defaultOffer == null) return 0;
        
        var tripSet = tripIds.ToHashSet();
        var addition = await offersRepository.GetOffersByUserId(userId,ct);
        addition = addition
            .Where(o => o.TripIds is { Count: > 0 } && o.TripIds.Any(tripId => tripSet.Contains(tripId)))
            .ToList();
        
        var offerChoosed = addition.FirstOrDefault(o=>o.ChoosedBy==userId&&o.OriginOfferId==offerId&&o.IsBought == false);
        if (offerChoosed == null) return 0;
        if(!await offersRepository.RemoveOffer(offerChoosed, ct))return 0;
        return await priceService.MinusOfferPrice(druftId,userId,offerChoosed);
    }

    public async Task<List<AdditionalOffers>> GetAllDefaultOffers(CancellationToken ct)
    {
        return await offersRepository.GetDefaultOffers(ct);
    }

    public async Task<bool> BuyUsersOffers(List<AdditionalOffers> offers,Guid userId, CancellationToken ct)
    {
        return await offersRepository.BuyOffersList(offers,userId, ct);
    }

    public async Task<bool> DeleteUsersOffersNotBought(Guid userId, CancellationToken ct)
    {
        return await offersRepository.DeleteAllNotBought(userId, ct);
    }
}