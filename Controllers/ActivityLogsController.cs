using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRentalSystem.Data;
using VehicleRentalSystem.Models;

namespace VehicleRentalSystem.Controllers;

[Authorize(Roles = "Admin")]
public class ActivityLogsController : Controller
{
    private readonly AppDbContext _db;

    public ActivityLogsController(AppDbContext db)
    {
        _db = db;
    }

    // GET: ActivityLogs
    public async Task<IActionResult> Index(string? category, string? search, int limit = 200)
    {
        var safeLimit = Math.Clamp(limit, 20, 1000);
        var query = _db.ActivityLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(category) &&
            !string.Equals(category, "All", StringComparison.OrdinalIgnoreCase))
        {
            var cat = category.Trim();
            query = query.Where(x => x.Category == cat);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x =>
                (x.UserEmail != null && x.UserEmail.ToLower().Contains(term)) ||
                x.Action.ToLower().Contains(term) ||
                x.Category.ToLower().Contains(term) ||
                x.Description.ToLower().Contains(term) ||
                (x.EntityName != null && x.EntityName.ToLower().Contains(term)) ||
                (x.EntityId != null && x.EntityId.ToLower().Contains(term)) ||
                (x.IpAddress != null && x.IpAddress.ToLower().Contains(term)));
        }

        var logs = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(safeLimit)
            .ToListAsync();

        ViewData["Category"] = string.IsNullOrWhiteSpace(category) ? "All" : category.Trim();
        ViewData["Search"] = search;
        ViewData["Limit"] = safeLimit;
        ViewData["TotalShown"] = logs.Count;
        ViewData["FailedLoginsCount"] = logs.Count(x => x.Action == "LoginFailed");
        ViewData["SuccessLoginsCount"] = logs.Count(x => x.Action == "LoginSuccess");

        return View(logs);
    }
}