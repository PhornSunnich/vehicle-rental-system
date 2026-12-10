using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRentalSystem.Data;
using VehicleRentalSystem.Models;
using VehicleRentalSystem.Services;

namespace VehicleRentalSystem.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class CustomersController : Controller
{
    private readonly AppDbContext _db;
    private readonly ActivityLogService _activityLog;

    public CustomersController(AppDbContext db, ActivityLogService activityLog)
    {
        _db = db;
        _activityLog = activityLog;
    }

    // GET: Customers
    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.Customers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.FullName.ToLower().Contains(term) ||
                c.Phone.ToLower().Contains(term) ||
                c.DriverLicenseNo.ToLower().Contains(term) ||
                (c.Email != null && c.Email.ToLower().Contains(term)));
        }

        ViewData["Search"] = search;

        var customers = await query
            .OrderBy(c => c.FullName)
            .ToListAsync();

        return View(customers);
    }

    // GET: Customers/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();

        var customer = await _db.Customers
            .Include(c => c.Bookings)
            .ThenInclude(b => b.Vehicle)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer is null) return NotFound();

        return View(customer);
    }

    // GET: Customers/Create
    public IActionResult Create()
    {
        return View(new Customer());
    }

    // POST: Customers/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer customer)
    {
        var normalizedLicense = customer.DriverLicenseNo.Trim().ToUpperInvariant();

        if (await _db.Customers.AnyAsync(c => c.DriverLicenseNo.ToUpper() == normalizedLicense))
        {
            ModelState.AddModelError(nameof(customer.DriverLicenseNo), "Driver license number is already registered.");
        }

        if (!ModelState.IsValid)
        {
            return View(customer);
        }

        customer.FullName = customer.FullName.Trim();
        customer.Phone = customer.Phone.Trim();
        customer.DriverLicenseNo = normalizedLicense;
        customer.Email = customer.Email?.Trim();
        customer.Address = customer.Address?.Trim();

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        await _activityLog.LogAsync(
            category: "Customer",
            action: "CustomerAdded",
            description: $"Registered customer '{customer.FullName}' (License: {customer.DriverLicenseNo}).",
            entityName: "Customer",
            entityId: customer.Id.ToString());

        TempData["SuccessMessage"] = $"Customer '{customer.FullName}' registered.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Customers/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var customer = await _db.Customers.FindAsync(id);
        if (customer is null) return NotFound();

        return View(customer);
    }

    // POST: Customers/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Customer customer)
    {
        if (id != customer.Id) return NotFound();

        var existing = await _db.Customers.FindAsync(id);
        if (existing is null) return NotFound();

        var normalizedLicense = customer.DriverLicenseNo.Trim().ToUpperInvariant();
        var duplicateLicense = await _db.Customers.AnyAsync(c =>
            c.Id != id && c.DriverLicenseNo.ToUpper() == normalizedLicense);

        if (duplicateLicense)
        {
            ModelState.AddModelError(nameof(customer.DriverLicenseNo), "Another customer already uses this driver license.");
        }

        if (!ModelState.IsValid)
        {
            return View(customer);
        }

        existing.FullName = customer.FullName.Trim();
        existing.Phone = customer.Phone.Trim();
        existing.DriverLicenseNo = normalizedLicense;
        existing.Email = customer.Email?.Trim();
        existing.Address = customer.Address?.Trim();

        await _db.SaveChangesAsync();

        await _activityLog.LogAsync(
            category: "Customer",
            action: "CustomerEdited",
            description: $"Updated customer '{existing.FullName}' (License: {existing.DriverLicenseNo}).",
            entityName: "Customer",
            entityId: existing.Id.ToString());

        TempData["SuccessMessage"] = $"Customer '{existing.FullName}' updated.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Customers/Delete/5
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();

        var customer = await _db.Customers
            .Include(c => c.Bookings)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer is null) return NotFound();

        return View(customer);
    }

    // POST: Customers/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var customer = await _db.Customers
            .Include(c => c.Bookings)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer is null) return NotFound();

        if (customer.Bookings.Any())
        {
            TempData["ErrorMessage"] = "Cannot delete a customer who has booking history.";
            return RedirectToAction(nameof(Index));
        }

        var customerName = customer.FullName;
        var licenseNo = customer.DriverLicenseNo;

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();

        await _activityLog.LogAsync(
            category: "Customer",
            action: "CustomerDeleted",
            description: $"Deleted customer '{customerName}' (License: {licenseNo}).",
            entityName: "Customer",
            entityId: id.ToString());

        TempData["SuccessMessage"] = $"Customer '{customerName}' deleted.";
        return RedirectToAction(nameof(Index));
    }
}