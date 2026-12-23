using System.ComponentModel.DataAnnotations;

namespace EventHub.Models;

public class Event
{
    public int Id { get; set; }
    [MaxLength(150)] public required string Title { get; set; }
    [MaxLength(200)] public string? Subtitle { get; set; }
    [MaxLength(500)] public string? Verse { get; set; }
    public string? Hymn { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    [MaxLength(300)] public string? PlaceName { get; set; }
    [MaxLength(500)] public string? MapsUrl { get; set; }
    [MaxLength(500)] public string? DriveUrl { get; set; }
    [MaxLength(200)] public string VenueImage { get; set; } = "venue.jpg";
    public bool IsActive { get; set; }
    public List<Station> Stations { get; set; } = [];
    public List<Facility> Facilities { get; set; } = [];
}

public class Station
{
    public int Id { get; set; }
    public int EventId { get; set; }
    [MaxLength(150)] public required string Title { get; set; }
    [MaxLength(300)] public string? Subtitle { get; set; }
    [MaxLength(200)] public string? Image { get; set; }
    public int Order { get; set; }
    public List<Material> Materials { get; set; } = [];
    public List<StationMessage> Messages { get; set; } = [];
    [MaxLength(32)] public string AccessKey { get; set; } = Guid.NewGuid().ToString("N")[..8];
}

public class Material
{
    public int Id { get; set; }
    public int StationId { get; set; }
    [MaxLength(150)] public required string Title { get; set; }
    [MaxLength(500)] public required string Url { get; set; }
    public MaterialType Type { get; set; }
}

public class Facility
{
    public int Id { get; set; }
    public int EventId { get; set; }
    [MaxLength(100)] public required string Name { get; set; }
    public FacilityType Type { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
}

public enum MaterialType { File, Video, Presentation }
public enum FacilityType { Toilet, Canteen, Hall, Pool, Gate }

public class StationMessage
{
    public int Id { get; set; }
    public int StationId { get; set; }
    [MaxLength(100)] public string? Sender { get; set; }
    [MaxLength(500)] public required string Text { get; set; }
    public DateTime SentAt { get; set; } = DateTime.Now;
}

public class Announcement
{
    public int Id { get; set; }
    [MaxLength(300)] public required string Text { get; set; }
    public DateTime SentAt { get; set; } = DateTime.Now;
}
