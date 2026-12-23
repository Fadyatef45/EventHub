using EventHub.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

public class NewsController(ApplicationDbContext db) : Controller
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> List() =>
        Json(await db.Announcements.OrderByDescending(a => a.Id).Take(30)
            .Select(a => new { a.Id, a.Text, a.SentAt }).ToListAsync());

    // عدد الإشعارات الأحدث من آخر واحد المستخدم شافه
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Count(int after) =>
        Json(new { count = await db.Announcements.CountAsync(a => a.Id > after) });
}
