using EventHub.Models;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Events.AnyAsync()) return;

        const string drive = "https://drive.google.com";
        db.Events.Add(new Event
        {
            Title = "Charisma 12", Subtitle = "Not Just Twelve",
            Hymn = "مش بس ١٢ واحد\nدول بقوا ربوات\n\nلفّوا العالم وكَرَزوا\nمن غير خوفٍ من عذابات\n\nوانتَ وأنا كمان نِكرز\nونشهد في كل الأوقات\n\nنبني الملكوت ونِخدم\nونِكنز في السما وزنات\n\nبكاريزما وشخصية قوية\nنِعلي في المسيح الأساسات\n\nمش بس ١٢ واحد\nفي كاريزما بقينا ألوفات!", IsActive = true,
            StartsAt = new(2027, 1, 29),
            EndsAt = new(2027, 1, 29),
            PlaceName = "ارض الفرح", MapsUrl = "https://maps.app.goo.gl/qsvpQ61NNbU58efr9", DriveUrl = drive,
            Stations =
            [
                new() { Title = "المحطة الأولى", Subtitle = "دراسة الكتاب", Image = "s1.jpg", Order = 1,
                        Materials = [new() { Title = "ملف الدراسة", Url = drive }] },
                new() { Title = "المحطة الثانية", Subtitle = "موضوع الجلسة", Image = "s2.jpg", Order = 2,
                        Materials = [new() { Title = "فيديو", Url = drive, Type = MaterialType.Video }] }
            ],
            Facilities =
            [
                new() { Name = "حمام 1", Type = FacilityType.Toilet, X = 17, Y = 10 },
                new() { Name = "الكانتين", Type = FacilityType.Canteen, X = 30, Y = 12 },
                new() { Name = "المسرح", Type = FacilityType.Hall, X = 33, Y = 47 },
                new() { Name = "حمام السباحة", Type = FacilityType.Pool, X = 59, Y = 30 },
                new() { Name = "البوابة", Type = FacilityType.Gate, X = 8, Y = 55 }
            ]
        });
        await db.SaveChangesAsync();
    }
}
