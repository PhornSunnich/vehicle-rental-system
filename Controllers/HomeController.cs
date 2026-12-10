using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRentalSystem.Data;
using VehicleRentalSystem.Models;

namespace VehicleRentalSystem.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalVehicles = await _db.Vehicles.CountAsync();
        ViewBag.AvailableVehicles = await _db.Vehicles.CountAsync(v => v.Status == VehicleStatus.Available);
        ViewBag.TotalCustomers = await _db.Customers.CountAsync();
        ViewBag.ActiveBookings = await _db.Bookings.CountAsync(b =>
            b.Status == BookingStatus.Active || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Pending);

        var completedRevenue = await _db.Bookings
            .Where(b => b.Status == BookingStatus.Completed)
            .SumAsync(b => (decimal?)b.TotalAmount) ?? 0m;

        ViewBag.CompletedRevenue = completedRevenue;
        ViewBag.TotalRevenue = completedRevenue;

        // Real monthly booking counts for the current year (Jan..Dec)
        var currentYear = DateTime.UtcNow.Year;
        var yearBookings = await _db.Bookings
            .Where(b => b.PickupAt.Year == currentYear)
            .Select(b => new { b.PickupAt.Month, b.Status })
            .ToListAsync();

        var completedByMonth = new int[12];
        var activeConfirmedByMonth = new int[12];
        var upcomingByMonth = new int[12];

        foreach (var item in yearBookings)
        {
            if (item.Month < 1 || item.Month > 12) continue;
            var idx = item.Month - 1;

            switch (item.Status)
            {
                case BookingStatus.Completed:
                    completedByMonth[idx]++;
                    break;
                case BookingStatus.Active:
                case BookingStatus.Confirmed:
                    activeConfirmedByMonth[idx]++;
                    break;
                case BookingStatus.Pending:
                    upcomingByMonth[idx]++;
                    break;
            }
        }

        ViewBag.CompletedByMonth = completedByMonth;
        ViewBag.ActiveConfirmedByMonth = activeConfirmedByMonth;
        ViewBag.UpcomingByMonth = upcomingByMonth;

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}