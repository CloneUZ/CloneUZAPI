using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

public interface IAdditionalOffersRepository
{
    public Task<List<AdditionalOffers>> GetDefaultOffers(CancellationToken ct);
    public Task<AdditionalOffers?> GetDefaultOfferById(Guid offerId,CancellationToken ct);

    public Task<List<AdditionalOffers>> GetOffersByUserId(Guid userId, CancellationToken ct);
    public Task<bool> AddOffer(AdditionalOffers offer, CancellationToken ct);
    public Task<bool> RemoveOffer(AdditionalOffers offer, CancellationToken ct);
    public Task<bool> DeleteAllNotBought(Guid userId, CancellationToken ct);
    public Task<bool> BuyOffersList(IReadOnlyList<AdditionalOffers> offers,Guid userId, CancellationToken ct);
}
public sealed class AdditionalOffersRepository(AppDbContext db):IAdditionalOffersRepository
{
    public async Task<List<AdditionalOffers>> GetDefaultOffers(CancellationToken ct)
    {
        return await db.AdditionalOffers.Where(o=>o.ChoosedBy == null && o.OriginOfferId == null).ToListAsync(ct);
    }

    public async Task<AdditionalOffers?> GetDefaultOfferById(Guid offerId,CancellationToken ct)
    {
        return await db.AdditionalOffers.FirstOrDefaultAsync(o => o.Id == offerId&&o.OriginOfferId == null&&o.ChoosedBy==null,ct);
    }

    public async Task<List<AdditionalOffers>> GetOffersByUserId(Guid userId, CancellationToken ct)
    {
        return await db.AdditionalOffers.Where(a=>a.ChoosedBy == userId && a.IsBought!=true).ToListAsync(ct);
    }

    public async Task<bool> AddOffer(AdditionalOffers offer, CancellationToken ct)
    {
        db.AdditionalOffers.Add(offer);
        var result = await db.SaveChangesAsync(ct);
        return result>0;
    }
    public async Task<bool> RemoveOffer(AdditionalOffers offer, CancellationToken ct)
    { 
        db.AdditionalOffers.Remove(offer);
        var result = await db.SaveChangesAsync(ct);
        return result>0;
    }

    public async Task<bool> DeleteAllNotBought(Guid userId, CancellationToken ct)
    {
        var offers = await GetOffersByUserId(userId, ct);
        db.AdditionalOffers.RemoveRange(offers);
        var result = await db.SaveChangesAsync(ct);
        return result>0;
    }

    public async Task<bool> BuyOffersList(IReadOnlyList<AdditionalOffers> offers,Guid userId, CancellationToken ct)
    {
        if (offers.Count == 0) return true;
        foreach (var offer in offers)
        {
            if(offer.ChoosedBy!=userId) return false;
            offer.IsBought = true;
        }

        return await db.SaveChangesAsync(ct)>0;
    }
}