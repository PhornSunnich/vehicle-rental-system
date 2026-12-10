using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRentalSystem.Data;
using VehicleRentalSystem.Models;
using VehicleRentalSystem.Services;

namespace VehicleRentalSystem.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class VehiclesController : Controller
{
    private readonly AppDbContext _db;
    private readonly ActivityLogService _activityLog;

    public VehiclesController(AppDbContext db, ActivityLogService activityLog)
    {
        _db = db;
        _activityLog = activityLog;
    }

    // GET: Vehicles
    public async Task<IActionResult> Index(string? search, VehicleType? typeFilter, VehicleStatus? statusFilter)
    {
        var query = _db.Vehicles.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(v =>
                v.PlateNumber.ToLower().Contains(term) ||
                v.Brand.ToLower().Contains(term) ||
                v.Model.ToLower().Contains(term));
        }

        if (typeFilter.HasValue)
        {
            query = query.Where(v => v.VehicleType == typeFilter.Value);
        }

        if (statusFilter.HasValue)
        {
            query = query.Where(v => v.Status == statusFilter.Value);
        }

        ViewData["Search"] = search;
        ViewData["TypeFilter"] = typeFilter;
        ViewData["StatusFilter"] = statusFilter;

        var vehicles = await query
            .OrderBy(v => v.VehicleType)
            .ThenBy(v => v.Brand)
            .ThenBy(v => v.Model)
            .ToListAsync();

        return View(vehicles);
    }

    // GET: Vehicles/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();

        var vehicle = await _db.Vehicles
            .Include(v => v.Bookings)
            .ThenInclude(b => b.Customer)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehicle is null) return NotFound();

        return View(vehicle);
    }

    // GET: Vehicles/Create
    public IActionResult Create()
    {
        return View(new Vehicle
        {
            Year = DateTime.Today.Year,
            Status = VehicleStatus.Available
        });
    }

    // POST: Vehicles/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Vehicle vehicle)
    {
        var normalizedPlate = (vehicle.PlateNumber ?? string.Empty).Trim().ToUpperInvariant();

        if (!string.IsNullOrEmpty(normalizedPlate) &&
            await _db.Vehicles.AnyAsync(v => v.PlateNumber.ToUpper() == normalizedPlate))
        {
            ModelState.AddModelError(nameof(vehicle.PlateNumber), "A vehicle with this plate number already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(vehicle);
        }

        vehicle.PlateNumber = normalizedPlate;
        vehicle.Brand = (vehicle.Brand ?? string.Empty).Trim();
        vehicle.Model = (vehicle.Model ?? string.Empty).Trim();

        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();

        await _activityLog.LogAsync(
            category: "Vehicle",
            action: "VehicleAdded",
            description: $"Added vehicle '{vehicle.Brand} {vehicle.Model}' ({vehicle.PlateNumber}, ${vehicle.DailyRate:N2}/day).",
            entityName: "Vehicle",
            entityId: vehicle.Id.ToString());

        TempData["SuccessMessage"] = $"Vehicle '{vehicle.Brand} {vehicle.Model}' ({vehicle.PlateNumber}) added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Vehicles/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var vehicle = await _db.Vehicles.FindAsync(id);
        if (vehicle is null) return NotFound();

        return View(vehicle);
    }

    // POST: Vehicles/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Vehicle vehicle)
    {
        if (id != vehicle.Id) return NotFound();

        var existing = await _db.Vehicles.FindAsync(id);
        if (existing is null) return NotFound();

        var normalizedPlate = (vehicle.PlateNumber ?? string.Empty).Trim().ToUpperInvariant();

        if (!string.IsNullOrEmpty(normalizedPlate))
        {
            var duplicatePlate = await _db.Vehicles.AnyAsync(v =>
                v.Id != id && v.PlateNumber.ToUpper() == normalizedPlate);

            if (duplicatePlate)
            {
                ModelState.AddModelError(nameof(vehicle.PlateNumber), "Another vehicle already uses this plate number.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(vehicle);
        }

        existing.PlateNumber = normalizedPlate;
        existing.Brand = (vehicle.Brand ?? string.Empty).Trim();
        existing.Model = (vehicle.Model ?? string.Empty).Trim();
        existing.Year = vehicle.Year;
        existing.VehicleType = vehicle.VehicleType;
        existing.DailyRate = vehicle.DailyRate;
        existing.HourlyRate = vehicle.HourlyRate;
        existing.SeatCount = vehicle.SeatCount;
        existing.EngineCc = vehicle.EngineCc;
        existing.Status = vehicle.Status;

        await _db.SaveChangesAsync();

        await _activityLog.LogAsync(
            category: "Vehicle",
            action: "VehicleEdited",
            description: $"Updated vehicle '{existing.Brand} {existing.Model}' ({existing.PlateNumber}, Status: {existing.Status}).",
            entityName: "Vehicle",
            entityId: existing.Id.ToString());

        TempData["SuccessMessage"] = $"Vehicle '{existing.PlateNumber}' updated.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Vehicles/Delete/5
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();

        var vehicle = await _db.Vehicles
            .Include(v => v.Bookings)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehicle is null) return NotFound();

        return View(vehicle);
    }

    // POST: Vehicles/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vehicle = await _db.Vehicles
            .Include(v => v.Bookings)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehicle is null) return NotFound();

        if (vehicle.Bookings.Any())
        {
            TempData["ErrorMessage"] = "Cannot delete a vehicle that has existing rental bookings.";
            return RedirectToAction(nameof(Index));
        }

        var plate = vehicle.PlateNumber;
        var label = $"{vehicle.Brand} {vehicle.Model}".Trim();

        _db.Vehicles.Remove(vehicle);
        await _db.SaveChangesAsync();

        await _activityLog.LogAsync(
            category: "Vehicle",
            action: "VehicleDeleted",
            description: $"Deleted vehicle '{label}' ({plate}).",
            entityName: "Vehicle",
            entityId: id.ToString());

        TempData["SuccessMessage"] = $"Vehicle '{plate}' deleted.";
        return RedirectToAction(nameof(Index));
    }
}