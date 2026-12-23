using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EventHub.Data;
using EventHub.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

[Authorize]
public class AdminController(ApplicationDbContext db, IConfiguration config, IWebHostEnvironment env) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Stations.AsNoTracking()
            .Include(s => s.Messages)
            .Where(s => db.Events.Any(e => e.Id == s.EventId && e.IsActive))
            .OrderBy(s => s.Order)
            .ToListAsync());

    public async Task<IActionResult> Station(int id)
    {
        if (id == 0) return View(new Station { Title = "" });
        var station = await db.Stations.AsNoTracking().Include(s => s.Materials)
            .FirstOrDefaultAsync(s => s.Id == id);
        return station is null ? NotFound() : View(station);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id, string? title, string? subtitle, int order, IFormFile? image)
    {
        if (string.IsNullOrWhiteSpace(title)) return Back(id, "اكتب اسم المحطة");

        Station? station;
        if (id == 0)
        {
            var ev = await db.Events.FirstOrDefaultAsync(e => e.IsActive);
            if (ev is null) return NotFound();
            station = new() { Title = title, EventId = ev.Id };
            db.Stations.Add(station);
        }
        else station = await db.Stations.FindAsync(id);
        if (station is null) return NotFound();

        if (image is not null)
        {
            var name = await Upload(image, "images", ".jpg", ".jpeg", ".png", ".webp");
            if (name is null) return Back(id, "الصورة لازم تكون jpg أو png أو webp");
            station.Image = name;
        }
        (station.Title, station.Subtitle, station.Order) = (title.Trim(), subtitle?.Trim(), order);
        await db.SaveChangesAsync();
        return Back(station.Id, "اتحفظ ✅");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetLogo(int id, IFormFile? image)
    {
        var station = await db.Stations.FindAsync(id);
        if (station is null) return NotFound();

        var name = image is null ? null : await Upload(image, "images", ".jpg", ".jpeg", ".png", ".webp");
        if (name is null) TempData["Status"] = "اللوجو لازم يكون jpg أو png أو webp";
        else
        {
            station.Image = name;
            await db.SaveChangesAsync();
            TempData["Status"] = "اللوجو اتغيّر ✅";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMaterial(int id, string? title, MaterialType type, string? url, IFormFile? file)
    {
        if (!await db.Stations.AnyAsync(s => s.Id == id)) return NotFound();
        if (file is not null)
        {
            var name = await Upload(file, "uploads", ".pdf", ".pptx", ".docx", ".jpg", ".png", ".mp4", ".mp3");
            if (name is null) return Back(id, "نوع الملف مش مسموح");
            url = Url.Content("~/uploads/" + name);
        }
        else if (!Uri.TryCreate(url, UriKind.Absolute, out var link) || (link.Scheme != "http" && link.Scheme != "https"))
            return Back(id, "ارفع ملف أو حط رابط صحيح");

        if (string.IsNullOrWhiteSpace(title)) return Back(id, "اكتب اسم المادة");
        db.Materials.Add(new() { StationId = id, Title = title.Trim(), Type = type, Url = url! });
        await db.SaveChangesAsync();
        return Back(id, "المادة اتضافت ✅");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMaterial(int id, int stationId)
    {
        await db.Materials.Where(m => m.Id == id).ExecuteDeleteAsync();
        return Back(stationId, "اتمسحت");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStation(int id)
    {
        await db.Stations.Where(s => s.Id == id).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Notify(string? text)
    {
        if (!string.IsNullOrWhiteSpace(text) && text.Length <= 300)
        {
            db.Announcements.Add(new() { Text = text.Trim() });
            await db.SaveChangesAsync();
            TempData["Status"] = "الإشعار اتبعت ✅";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearNews()
    {
        await db.Announcements.ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Back(int id, string status)
    {
        TempData["Status"] = status;
        return RedirectToAction(nameof(Station), new { id });
    }

    private async Task<string?> Upload(IFormFile file, string folder, params string[] allowed)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext)) return null;
        var dir = Path.Combine(env.WebRootPath, folder);
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid():N}{ext}";
        await using var stream = System.IO.File.Create(Path.Combine(dir, name));
        await file.CopyToAsync(stream);
        return name;
    }

    [AllowAnonymous]
    public IActionResult Login() => View();

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string? password)
    {
        var expected = config["AdminPassword"];
        if (string.IsNullOrEmpty(expected) || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(password ?? ""), Encoding.UTF8.GetBytes(expected)))
        {
            ViewData["Error"] = "الباسورد غلط";
            return View();
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin")],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
