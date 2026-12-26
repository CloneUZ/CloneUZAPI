namespace CloneUZ.Api.Contracts.Common;

public sealed record TicketDto
{
    public Guid Id{ get; init; }
    
    // Початкова і кінцева точки клієнта
    // First and last client's points
    public string From{get;init;} = string.Empty;
    public string To{get;init;} = string.Empty;
    
    public decimal Price{get;init;}
    
    // Початкова і кінцева станції на повному маршруті
    // First and last stations on the full route
    public string FromOrigin{get;init;} = string.Empty;
    public string ToOrigin{get;init;} = string.Empty;
    
    // Інформація щодо номерів місць, вагонів та потяга
    // Information about seat numbers, wagon numbers, and the train
    public int TrainNumber{ get; init; }
    public IReadOnlyList<int> WagonNumbers { get; init; } = [];
    public IReadOnlyList<int> Seats { get; init; } = [];
    
    // Інформація про пасажира
    // Information about the client
    public string FirstName{get;init;} = string.Empty;
    public string LastName{get;init;} = string.Empty;
    
    // Список типів вагонів, у яких куплені місця
    // List of wagon types for the client's seats
    public IReadOnlyList<string> WagonTypes{get;init;} = [];
    
    // Інформація про часовий проміжок у дорозі
    // Information about the time spent traveling
    public TimeOnly  StartTime{ get; init; }
    public TimeOnly EndTime{ get; init; }
    
    public DateOnly StartDate{ get; init; }
    public DateOnly EndDate{ get; init; }
    
    public TimeSpan FullDuration{ get; init; }

    // Список додаткових пропозицій у дорозі
    // List of extra offers available on board
    public IReadOnlyList<string> ExtraOffers { get; init; }  = [];

    // Інформація для QR/PDF: тут зберігається TicketDto у форматі JSON
    // Information for QR/PDF: contains TicketDto in JSON format
    public string QrTocken{get;init;} = string.Empty;
}