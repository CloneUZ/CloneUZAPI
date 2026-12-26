namespace CloneUZ.Api.Contracts.Responses;

public sealed record FindTicket
{
    public required int From { get; init; }
    public required int To { get; init; }
    
    public required DateOnly Date { get; init; }
    
    public required int TransfersCount { get; init; }
    
    public IReadOnlyList<string>? TimeStartLimits { get; init; }
    public uint? FullRouteTimeLimit { get; init; }
    
    public IReadOnlyList<string>? TrainsType { get; init; }
    
    public required uint PriceFrom { get; init; }
    public required uint PriceTo { get; init; }
}