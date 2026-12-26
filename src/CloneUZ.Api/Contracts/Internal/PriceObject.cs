using CloneUZ.Api.Domain;

namespace CloneUZ.Api.Contracts.Internal;

public sealed record PriceObject
{
    public decimal Price { get; init; }
    public decimal OriginPrice { get; init; }
    public decimal RouteWithWagonPrice { get; init; }
    public IReadOnlyList<int> LastWagonNumbers { get; init; } = [];
    public decimal ExtaraPrice { get; init; }
    public WagonType WagonType { get; init; }
}