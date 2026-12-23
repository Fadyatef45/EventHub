using System.Globalization;
using System.Text.Json;
using EventHub.Data;
using EventHub.Models;
using EventHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public class VenueController(ApplicationDbContext db, IWebHostEnvironment env) : Controller
{
    private Task<Event?> Active() =>
        db.Events.Include(e => e.Facilities).FirstOrDefaultAsync(e => e.IsActive);

    public async Task<IActionResult> Index() =>
        await Active() is { } ev ? View(ev) : NotFound();

    [HttpPost]
    public async Task<IActionResult> AddPlace(string? name, FacilityType type, string x, string y)
    {
        var ev = await Active();
        if (ev is not null && !string.IsNullOrWhiteSpace(name) && Enum.IsDefined(type)
            && double.TryParse(x, CultureInfo.InvariantCulture, out var px)
            && double.TryParse(y, CultureInfo.InvariantCulture, out var py))
        {
            ev.Facilities.Add(new() { Name = name.Trim(), Type = type, X = px, Y = py });
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeletePlace(int id)
    {
        await db.Facilities.Where(f => f.Id == id).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult SavePath(string points)
    {
        var path = JsonSerializer.Deserialize<List<double[]>>(points);
        if (path is { Count: >= 2 } && path.All(p => p.Length == 2))
        {
            var data = VenueFile.Load(env);
            data.Paths.Add(path);
            VenueFile.Save(env, data);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult UndoPath()
    {
        var data = VenueFile.Load(env);
        if (data.Paths.Count > 0) data.Paths.RemoveAt(data.Paths.Count - 1);
        VenueFile.Save(env, data);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult SetWidth(string width)
    {
        if (double.TryParse(width, CultureInfo.InvariantCulture, out var meters) && meters > 0)
        {
            var data = VenueFile.Load(env);
            data.Width = meters;
            VenueFile.Save(env, data);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetImage(IFormFile? image)
    {
        var ev = await Active();
        var ext = Path.GetExtension(image?.FileName ?? "").ToLowerInvariant();
        if (ev is not null && image is not null && ext is ".jpg" or ".jpeg" or ".png" or ".webp")
        {
            var name = $"venue-{Guid.NewGuid():N}{ext}";
            await using var stream = System.IO.File.Create(Path.Combine(env.WebRootPath, "images", name));
            await image.CopyToAsync(stream);
            ev.VenueImage = name;
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
