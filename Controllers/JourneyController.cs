using EventHub.Data;
using EventHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

public record JourneyModel(Schedule Schedule, int Team, Dictionary<int, string> Stations,
    Dictionary<int, string>? Places = null);

public class JourneyController(ApplicationDbContext db, IWebHostEnvironment env) : Controller
{
    private Task<Dictionary<int, string>> Stations() => db.Stations
        .Where(s => db.Events.Any(e => e.Id == s.EventId && e.IsActive))
        .OrderBy(s => s.Order)
        .ToDictionaryAsync(s => s.Id, s => s.Title);

    private int? Team() =>
        int.TryParse(Request.Cookies["team"], out var t) && t >= 0 && t < Schedule.TeamCount ? t : null;

    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index() => Team() is { } team
        ? View(new JourneyModel(ScheduleFile.Load(env), team, await Stations()))
        : RedirectToAction(nameof(Choose));

    // الاختيار مرة واحدة بس
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Choose() =>
        Team() is null ? View(ScheduleFile.Load(env)) : RedirectToAction(nameof(Index));

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Choose(int team)
    {
        if (team < 0 || team >= Schedule.TeamCount) return BadRequest();
        if (Team() is null)
            Response.Cookies.Append("team", team.ToString(), new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddYears(1), HttpOnly = true, IsEssential = true
            });
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    public async Task<IActionResult> Edit()
    {
        var places = await db.Facilities
            .Where(f => db.Events.Any(e => e.Id == f.EventId && e.IsActive))
            .ToDictionaryAsync(f => f.Id, f => f.Name);
        return View(new JourneyModel(ScheduleFile.Load(env), 0, await Stations(), places));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public IActionResult SaveTeams(List<string?> teams)
    {
        var data = ScheduleFile.Load(env);
        data.Teams = Enumerable.Range(0, Schedule.TeamCount)
            .Select(i => teams.ElementAtOrDefault(i) ?? $"فريق {i + 1}").ToList();
        ScheduleFile.Save(env, data);
        TempData["Status"] = "أسامي الفرق اتحفظت ✅";
        return RedirectToAction(nameof(Edit));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public IActionResult SavePlaces(Dictionary<int, int?> places)
    {
        var data = ScheduleFile.Load(env);
        data.StationPlaces = places.Where(p => p.Value != null).ToDictionary(p => p.Key, p => p.Value!.Value);
        ScheduleFile.Save(env, data);
        TempData["Status"] = "أماكن المحطات اتحفظت ✅";
        return RedirectToAction(nameof(Edit));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(List<Slot> slots)
    {
        var data = ScheduleFile.Load(env);
        // الصف الفاضي بيتمسح، والترتيب بالوقت
        data.Slots = slots.Where(s => s.Common != null || s.Stations.Any(id => id != null))
            .OrderBy(s => s.Time).ToList();
        ScheduleFile.Save(env, data);

        // تنبيه لو فريق متكرر في نفس المحطة
        var names = await Stations();
        var repeated = data.Teams.SelectMany((team, t) => data.Slots
            .Where(s => s.Common == null && s.Stations.ElementAtOrDefault(t) != null)
            .GroupBy(s => s.Stations[t]!.Value)
            .Where(g => g.Count() > 1)
            .Select(g => $"{team} متكرر في {names.GetValueOrDefault(g.Key)}"));
        TempData["Status"] = repeated.Any() ? "اتحفظ، بس خد بالك: " + string.Join("، ", repeated) : "اتحفظ ✅";
        return RedirectToAction(nameof(Edit));
    }
}
