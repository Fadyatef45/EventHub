using System.Text.Json;

namespace EventHub.Services;

public class Slot
{
    public string? Time { get; set; }
    public string? Common { get; set; }          // فقرة لكل الفرق: افتتاحية، بريك...
    public List<int?> Stations { get; set; } = []; // رقم المحطة لكل فريق
}

public class Schedule
{
    public const int TeamCount = 8;
    public List<string> Teams { get; set; } = Enumerable.Range(1, TeamCount).Select(i => $"فريق {i}").ToList();
    public List<Slot> Slots { get; set; } = [];
    public Dictionary<int, int> StationPlaces { get; set; } = []; // محطة -> مكان على الخريطة
}

public static class ScheduleFile
{
    private static string Location(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "schedule.json");

    public static Schedule Load(IWebHostEnvironment env) => File.Exists(Location(env))
        ? JsonSerializer.Deserialize<Schedule>(File.ReadAllText(Location(env)))!
        : new();

    public static void Save(IWebHostEnvironment env, Schedule data) =>
        File.WriteAllText(Location(env), JsonSerializer.Serialize(data));
}
