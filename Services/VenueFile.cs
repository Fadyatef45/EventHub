using System.Text.Json;

namespace EventHub.Services;

// الممرات متخزنة في ملف عشان منحتاجش نمسح الداتا بيز
public class VenueData
{
    public double Width { get; set; }   // عرض الصورة الحقيقي بالمتر
    public List<List<double[]>> Paths { get; set; } = [];
}

public static class VenueFile
{
    private static string File(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "venue-paths.json");

    public static VenueData Load(IWebHostEnvironment env) => System.IO.File.Exists(File(env))
        ? JsonSerializer.Deserialize<VenueData>(System.IO.File.ReadAllText(File(env)), JsonSerializerOptions.Web)!
        : new();

    public static void Save(IWebHostEnvironment env, VenueData data) =>
        System.IO.File.WriteAllText(File(env), JsonSerializer.Serialize(data, JsonSerializerOptions.Web));
}
