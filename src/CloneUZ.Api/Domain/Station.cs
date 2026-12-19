using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CloneUZ.Api.Domain;

public sealed class Station
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Code { get; set; }
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;
    [MaxLength(255)]
    public string City { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public List<RouteStation> RouteStations { get; set; } = new List<RouteStation>();
}