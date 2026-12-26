namespace CloneUZ.Api.Domain;

public sealed class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    // Посилання на рейс (таблиця руху потяга)
    // Reference to the TrainRun table
    public Guid TrainRunId { get; set; }
    // Посилання на користувача
    // Reference to the Users table
    public Guid UserId { get; set; }

    // Списки з інформацією про місця пасажира в БД
    // Lists containing passenger seat details in the database
    public List<int> WagonNumbers { get; set; } = [];
    public List<string> WagonsTypes { get; set; } = [];
    public List<int> SeatNumbers { get; set; } = [];
    
    // Маршрут поїздки: станція відправлення та прибуття
    // Trip route: origin and destination stations
    public string From { get; set; } = string.Empty;
    public string To { get; set; } =  string.Empty;
    
    // Тривалість поїздки та дата її завершення
    // Trip duration and end date
    public TimeSpan FullDuration { get; set; }
    public DateOnly EndedDate { get; set; }
    
    // Вартість квитка до оплати
    // Ticket price payable by the passenger
    public decimal Price { get; set; }
    // Статус квитка
    // Ticket status
    public string Status { get; set; } = string.Empty;
    // Дані для QR/PDF: серіалізований TicketDto у форматі JSON
    // Data for QR/PDF: serialized TicketDto in JSON format
    public string? QrToken { get; set; }

    public List<AdditionalOffers> AdditionalOffers { get; set; } = [];
    public TrainRun TrainRun { get; set; } =  null!;
    public User User { get; set; } =  null!;
}