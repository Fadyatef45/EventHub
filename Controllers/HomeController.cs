using EventHub.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        // أول مرة: لازم يختار فريقه
        if (!Request.Cookies.ContainsKey("team")) return RedirectToAction("Choose", "Journey");

        var ev = await db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.IsActive);
        if (ev is null) return NotFound();
        ViewData["EventTitle"] = ev.Title;
        return View(ev);
    }
}
