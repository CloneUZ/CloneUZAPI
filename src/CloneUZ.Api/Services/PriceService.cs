using CloneUZ.Api.Domain;
using StackExchange.Redis;
using CloneUZ.Api.Contracts.Internal;
using System.Text.Json;
using CloneUZ.Api.Data;

namespace CloneUZ.Api.Services;

public interface IPriceService
{
    public Task AddPriceRedis(Guid druftId, decimal price);
    public Task<decimal?> GetPriceFromRedis(Guid druftId);
    public Task<decimal> RoutePrice(double avgSpeed, double hours, decimal pricePerKilometer);
    //public Task<decimal> WagonsPrice(Guid druftId, Guid tripId, int wagonNumber, CancellationToken ct);
    public Task<decimal> PlusWagonsPrice(Guid druftId, Guid tripId, int wagonNumber, CancellationToken ct);
    public Task<decimal?> MinusWagonsPrice(Guid druftId, Guid tripId, int wagonNumber, CancellationToken ct);
    public Task<IReadOnlyDictionary<string, decimal>?> GetWagonsPrices(Guid druftId);
    public Task<decimal> PlusOfferPrice(Guid druftId,Guid userId, AdditionalOffers offer);
    public Task<decimal> MinusOfferPrice(Guid druftId, Guid userId, AdditionalOffers offer);

}
public sealed class PriceService(IDatabase _database,ISeatRepository seatRepository):IPriceService
{
    private static decimal PlatzkartPrice = 50;
    
    private static decimal Lux = (decimal)3.5714;
    private static decimal Compartment = (decimal)1.1428;
    
    private static readonly TimeSpan DraftTTL = TimeSpan.FromMinutes(25);
    private static readonly string redisKey = "custom-price-for:";
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private static decimal RoundPrice(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
    private async Task<bool> UpdatePriceRedis(Guid druftId,PriceObject priceObject)
    {
        string key =  redisKey+druftId;
        var value =  JsonSerializer.Serialize(priceObject);
        
        var result = await _database.StringSetAsync(key, value, DraftTTL);
        if (result == false) return false;
        return true;
    }

    private decimal CountWagonPrice(decimal price, WagonType wagonType)
    {
        switch (wagonType)
        {
            case WagonType.Compartment:
                price = (price+PlatzkartPrice) * Compartment;
                break;
            case WagonType.Platzkart:
                price += PlatzkartPrice;
                break;
            case WagonType.Lux:
                price = (price + PlatzkartPrice) * Lux;
                break;
        }
        return RoundPrice(price);
    }
    
    public async Task AddPriceRedis(Guid druftId, decimal price)
    {
        string key = redisKey+druftId;
        PriceObject priceObject = new PriceObject()
        {
            Price = price,
            WagonType = WagonType.Platzkart,
            OriginPrice = price - PlatzkartPrice,
            RouteWithWagonPrice = price,
            LastWagonNumbers = [],
            ExtaraPrice = 0
        };
        var value =  JsonSerializer.Serialize(priceObject);
        await _database.StringSetAsync(key, value,DraftTTL);
    }

    public async Task<PriceObject?> GetInfoFromRedis(Guid druftId)
    {
        string key = redisKey+druftId;
        var value = await _database.StringGetSetExpiryAsync(key,DraftTTL);
        if  (value.IsNullOrEmpty) return null;
        try
        {
            var priceObject = JsonSerializer.Deserialize<PriceObject>(value.ToString(), JsonOptions);
            if (priceObject is null)
            {
                await _database.KeyDeleteAsync(key);
                return null;
            }

            return priceObject;
        }
        catch (JsonException)
        {
            // За бажанням: _logger.LogWarning(ex, "Corrupted PriceObject JSON in Redis for draft {DraftId}", druftId);
            await _database.KeyDeleteAsync(key);
            return null;
        }
    }
    public async Task<decimal?> GetPriceFromRedis(Guid druftId)
    {
        var result = await GetInfoFromRedis(druftId);
        if (result == null) return null;
        return result.Price;
    }

    public async Task<IReadOnlyDictionary<string, decimal>?> GetWagonsPrices(Guid druftId)
    {
        Dictionary<string, decimal> result = new Dictionary<string, decimal>();
        var priceObject = await GetInfoFromRedis(druftId);
        if(priceObject == null) return null;
        
        foreach (var wagonType in Enum.GetValues<WagonType>())
        {
            result[wagonType.ToString()] = CountWagonPrice(priceObject.OriginPrice,wagonType);
        }

        return result;
    }
    
    public async Task<decimal> RoutePrice(double avgSpeed,double hours,decimal pricePerKilometer)
    {
        double killometrs = avgSpeed * hours;
        decimal price = pricePerKilometer * (decimal)killometrs + PlatzkartPrice;
        return RoundPrice(price);
    }

    public async Task<decimal> PlusWagonsPrice(Guid druftId ,Guid tripId,int wagonNumber,CancellationToken ct)
    {
        var priceObject = await GetInfoFromRedis(druftId);
        if(priceObject == null) return 0;

        var wagonType = await seatRepository.GetWagonTypeAsync(tripId,wagonNumber,ct);
        if (wagonType == null) return 0;
        
        decimal price = priceObject.RouteWithWagonPrice + CountWagonPrice(priceObject.OriginPrice, wagonType.Value);
        
        var wagonsList = priceObject.LastWagonNumbers?.ToList() ?? [];
        if (wagonsList.Count == 0 && priceObject.WagonType == WagonType.Platzkart &&
            priceObject.RouteWithWagonPrice == (priceObject.OriginPrice + PlatzkartPrice))
        {
            price -= PlatzkartPrice;
        }

        price = RoundPrice(price);
        wagonsList.Add(wagonNumber);
        var result = await UpdatePriceRedis(druftId,new PriceObject { Price = price+priceObject.ExtaraPrice , WagonType = wagonType.Value,OriginPrice = priceObject.OriginPrice,RouteWithWagonPrice = price,ExtaraPrice = priceObject.ExtaraPrice,LastWagonNumbers =  wagonsList}); 
        if(result == false) return 0;
        return price+priceObject.ExtaraPrice;
    }
    public async Task<decimal?> MinusWagonsPrice(Guid druftId ,Guid tripId,int wagonNumber,CancellationToken ct)
    {
        var priceObject = await GetInfoFromRedis(druftId);
        if(priceObject == null) return null;

        var wagonType = await seatRepository.GetWagonTypeAsync(tripId,wagonNumber,ct);
        if (wagonType == null) return null;
        
        var wagonsList = priceObject.LastWagonNumbers?.ToList() ?? [];
        if (!wagonsList.Contains(wagonNumber)) return null;

        decimal price;
        wagonsList.Remove(wagonNumber);
        if (wagonsList.Count == 0)
        {
            price = 0;
        }
        else
        {
            decimal wagonCost = CountWagonPrice(priceObject.OriginPrice, wagonType.Value);
            price = priceObject.RouteWithWagonPrice - wagonCost;
            if (price < 0) price = 0;
        }
        price = RoundPrice(price);
        var result = await UpdatePriceRedis(druftId,new PriceObject { Price = price+priceObject.ExtaraPrice, WagonType = wagonType.Value,OriginPrice = priceObject.OriginPrice,RouteWithWagonPrice = price,ExtaraPrice = priceObject.ExtaraPrice,LastWagonNumbers = wagonsList}); 
        if(result == false) return null;
        return price+priceObject.ExtaraPrice;
    }
    public async Task<decimal> PlusOfferPrice(Guid druftId,Guid userId,AdditionalOffers offer)
    {
        if(offer.ChoosedBy!= userId) return 0;
        var priceObject = await GetInfoFromRedis(druftId);
        if(priceObject == null) return 0;
        decimal offerPrice = priceObject.ExtaraPrice+offer.Price;
        decimal price = priceObject.RouteWithWagonPrice+offerPrice;
        var result = await UpdatePriceRedis(druftId,new PriceObject { Price = price , WagonType =priceObject.WagonType,OriginPrice = priceObject.OriginPrice,RouteWithWagonPrice = priceObject.RouteWithWagonPrice,ExtaraPrice = offerPrice,LastWagonNumbers = priceObject.LastWagonNumbers});
        if(result == false) return 0;
        return price;
    }
    public async Task<decimal> MinusOfferPrice(Guid druftId,Guid userId,AdditionalOffers offer)
    {
        if(offer.ChoosedBy!= userId) return 0;
        var priceObject = await GetInfoFromRedis(druftId);
        if(priceObject == null) return 0;
        if (offer.Price > priceObject.ExtaraPrice) return 0;
        decimal offerPrice = priceObject.ExtaraPrice - offer.Price;
        var price = priceObject.RouteWithWagonPrice+offerPrice;
        var result = await UpdatePriceRedis(druftId,new PriceObject {Price = price  , WagonType =priceObject.WagonType,OriginPrice = priceObject.OriginPrice,RouteWithWagonPrice = priceObject.RouteWithWagonPrice,ExtaraPrice = offerPrice,LastWagonNumbers = priceObject.LastWagonNumbers});
        if(result == false) return 0;
        return price;
    }
}