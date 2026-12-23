using EventHub.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

public class MaterialsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var ev = await db.Events.AsNoTracking()
            .Include(e => e.Stations.OrderBy(s => s.Order)).ThenInclude(s => s.Materials)
            .FirstOrDefaultAsync(e => e.IsActive);
        if (ev is null) return NotFound();
        ViewData["EventTitle"] = ev.Title;
        return View(ev);
    }

    public async Task<IActionResult> Details(int id)
    {
        var station = await db.Stations.AsNoTracking()
            .Include(s => s.Materials)
            .FirstOrDefaultAsync(s => s.Id == id);
        return station is null ? NotFound() : View(station);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int id, string? sender, string? text)
    {
        if (!await db.Stations.AnyAsync(s => s.Id == id)) return NotFound();

        text = text?.Trim();
        sender = sender?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 500 || sender?.Length > 100)
        {
            TempData["Status"] = "اكتب رسالة لا تزيد عن 500 حرف.";
        }
        else
        {
            db.StationMessages.Add(new() { StationId = id, Sender = sender, Text = text });
            await db.SaveChangesAsync();
            TempData["Status"] = "رسالتك وصلت ✅";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // صفحة المسؤول عن الفقرة: لازم المفتاح السري
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Inbox(int id, string? key)
    {
        var station = await db.Stations.AsNoTracking()
            .Include(s => s.Messages.OrderByDescending(m => m.Id))
            .FirstOrDefaultAsync(s => s.Id == id && s.AccessKey == key);
        return station is null ? NotFound() : View(station);
    }
}

public class MapController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var ev = await db.Events.AsNoTracking()
            .Include(e => e.Facilities).Include(e => e.Stations)
            .FirstOrDefaultAsync(e => e.IsActive);
        if (ev is null) return NotFound();
        ViewData["EventTitle"] = ev.Title;
        return View(ev);
    }
}
