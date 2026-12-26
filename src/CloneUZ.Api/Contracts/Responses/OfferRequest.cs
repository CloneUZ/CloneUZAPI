namespace CloneUZ.Api.Contracts.Responses;

public sealed record OfferRequest
{
    public IReadOnlyList<Guid> tripIds { get; init; } = [];
    public Guid offerId {get; init; }
    public Guid draftId {get; init; }
}