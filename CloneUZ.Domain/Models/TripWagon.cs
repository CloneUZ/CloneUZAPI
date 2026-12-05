using CloneUZ.Domain.Enums;

namespace CloneUZ.Domain.Models;

public sealed class TripWagon 
{ 
        public Guid TripId { get; set; }
        public int Number { get; set; }
        public WagonType Type { get; set; }
}