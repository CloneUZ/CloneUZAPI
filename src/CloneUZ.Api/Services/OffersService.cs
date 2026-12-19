using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;

namespace CloneUZ.Api.Services;

public interface IOffersService
{
    public Task<bool> SelectOffer(List<Guid> tripIds, Guid offerId, Guid userId, CancellationToken ct);
    public Task<bool> CancelOffer(List<Guid> tripIds, Guid offerId, Guid userId, CancellationToken ct);
    public Task<List<AdditionalOffers>> GetAllDefaultOffers(CancellationToken ct);
}
public sealed class OffersService(IAdditionalOffersRepository offersRepository):IOffersService
{
    public async Task<bool> SelectOffer(List<Guid> tripIds,Guid offerId, Guid userId, CancellationToken ct)
    {
        var defaultOffer = await offersRepository.GetDefaultOfferById(offerId, ct);
        if (defaultOffer == null) return false;
        
        var tripSet = tripIds.ToHashSet();
        var addition = await offersRepository.GetOffersByUserId(userId,ct);
        addition = addition
            .Where(o => o.TripIds is { Count: > 0 } && o.TripIds.Any(tripId => tripSet.Contains(tripId)))
            .ToList();
        
        var offerChoosed = addition.FirstOrDefault(o=>o.ChoosedBy==userId&&o.OriginOfferId==offerId);
        if (offerChoosed != null) return false;
        var offer = new AdditionalOffers()
        {
            Type = defaultOffer.Type,
            Price = defaultOffer.Price,
            ChoosedBy = userId,
            TripIds = tripIds.ToList(),
            OriginOfferId = offerId
        };
        return await offersRepository.AddOffer(offer, ct);
    }

    public async Task<bool> CancelOffer(List<Guid> tripIds,Guid offerId, Guid userId, CancellationToken ct)
    {
        var defaultOffer = await offersRepository.GetDefaultOfferById(offerId, ct);
        if (defaultOffer == null) return false;
        
        var tripSet = tripIds.ToHashSet();
        var addition = await offersRepository.GetOffersByUserId(userId,ct);
        addition = addition
            .Where(o => o.TripIds is { Count: > 0 } && o.TripIds.Any(tripId => tripSet.Contains(tripId)))
            .ToList();
        
        var offerChoosed = addition.FirstOrDefault(o=>o.ChoosedBy==userId&&o.OriginOfferId==offerId);
        if (offerChoosed == null) return false;
        
        return await offersRepository.RemoveOffer(offerChoosed, ct);
    }

    public async Task<List<AdditionalOffers>> GetAllDefaultOffers(CancellationToken ct)
    {
        return await offersRepository.GetDefaultOffers(ct);
    }
}