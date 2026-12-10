using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VehicleRentalSystem.Data;
using VehicleRentalSystem.Models;
using VehicleRentalSystem.Services;

namespace VehicleRentalSystem.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class BookingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly BookingService _bookingService;
    private readonly RentalPricingService _pricingService;
    private readonly ActivityLogService _activityLog;

    public BookingsController(
        AppDbContext db,
        BookingService bookingService,
        RentalPricingService pricingService,
        ActivityLogService activityLog)
    {
        _db = db;
        _bookingService = bookingService;
        _pricingService = pricingService;
        _activityLog = activityLog;
    }

    // GET: Bookings
    public async Task<IActionResult> Index(BookingStatus? statusFilter)
    {
        var query = _db.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Vehicle)
            .AsQueryable();

        if (statusFilter.HasValue)
        {
            query = query.Where(b => b.Status == statusFilter.Value);
        }

        ViewBag.SelectedStatus = statusFilter;

        var bookings = await query
            .OrderByDescending(b => b.Id)
            .ToListAsync();

        return View(bookings);
    }

    // GET: Bookings/Create
    public async Task<IActionResult> Create()
    {
        var vm = new BookingCreateViewModel();
        await PopulateSelectListsAsync(vm);
        return View(vm);
    }

    // POST: Bookings/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingCreateViewModel model, string? submitAction)
    {
        await PopulateSelectListsAsync(model);

        if (model.ExpectedReturnAt <= model.PickupAt)
        {
            ModelState.AddModelError(nameof(model.ExpectedReturnAt), "Expected return date/time must be after pickup date/time.");
        }

        if (submitAction == "calculate")
        {
            if (model.VehicleId > 0 && model.ExpectedReturnAt > model.PickupAt)
            {
                var vehicle = await _db.Vehicles.FindAsync(model.VehicleId);
                if (vehicle is not null)
                {
                    var breakdown = _pricingService.Calculate(
                        vehicle,
                        model.PickupAt,
                        model.ExpectedReturnAt,
                        model.ExtraFees,
                        model.DiscountAmount);

                    model.PreviewBillingDays = breakdown.BillingDays;
                    model.PreviewBaseAmount = breakdown.BaseAmount;
                    model.PreviewTotal = breakdown.TotalAmount;
                }
            }

            return View(model);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _bookingService.CreateBookingAsync(
            model.CustomerId,
            model.VehicleId,
            model.PickupAt,
            model.ExpectedReturnAt,
            model.ExtraFees,
            model.DiscountAmount);

        if (!result.Ok || result.Booking is null)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        await _activityLog.LogAsync(
            category: "Booking",
            action: "BookingCreated",
            description: $"Created booking '{result.Booking.BookingCode}' (Customer ID: {model.CustomerId}, Vehicle ID: {model.VehicleId}, Total: ${result.Booking.TotalAmount:N2}).",
            entityName: "Booking",
            entityId: result.Booking.Id.ToString());

        TempData["SuccessMessage"] = $"Booking '{result.Booking.BookingCode}' created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST: Bookings/Pickup/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pickup(int id)
    {
        var result = await _bookingService.PickupAsync(id);
        if (!result.Ok)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            await _activityLog.LogAsync(
                category: "Booking",
                action: "BookingPickedUp",
                description: $"Marked booking ID {id} as picked up (Active).",
                entityName: "Booking",
                entityId: id.ToString());

            TempData["SuccessMessage"] = "Vehicle marked as picked up (Active).";
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: Bookings/Return/5
    public async Task<IActionResult> Return(int? id)
    {
        if (id is null) return NotFound();

        var booking = await _db.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Vehicle)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (booking is null) return NotFound();

        return View(booking);
    }

    // POST: Bookings/Return/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(
        int id,
        DateTime? actualReturnAt,
        decimal extraFees = 0m,
        decimal discountAmount = 0m,
        PaymentStatus? paymentStatus = null,
        bool sendToMaintenance = false)
    {
        var safeExtraFees = Math.Max(0m, extraFees);
        var safeDiscount = Math.Max(0m, discountAmount);
        var normalizedReturnAt = NormalizeToUtc(actualReturnAt);

        var result = await _bookingService.SettleReturnAsync(
            id,
            normalizedReturnAt,
            safeExtraFees,
            sendToMaintenance);

        if (!result.Ok)
        {
            var booking = await _db.Bookings
                .Include(b => b.Customer)
                .Include(b => b.Vehicle)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking is null) return NotFound();

            booking.ActualReturnAt = actualReturnAt;
            booking.ExtraFees = safeExtraFees;
            booking.DiscountAmount = safeDiscount;
            if (paymentStatus.HasValue)
            {
                booking.PaymentStatus = paymentStatus.Value;
            }

            ModelState.AddModelError(string.Empty, result.Error ?? "Unable to complete return.");
            return View(booking);
        }

        var updatedBooking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == id);
        if (updatedBooking is not null)
        {
            updatedBooking.DiscountAmount = safeDiscount;
            updatedBooking.TotalAmount = Math.Max(0m, updatedBooking.BaseAmount + updatedBooking.ExtraFees - safeDiscount);
            if (paymentStatus.HasValue)
            {
                updatedBooking.PaymentStatus = paymentStatus.Value;
            }
            await _db.SaveChangesAsync();
        }

        var finalTotal = updatedBooking?.TotalAmount ?? 0m;
        var bookingCode = updatedBooking?.BookingCode ?? $"ID {id}";

        await _activityLog.LogAsync(
            category: "Booking",
            action: "BookingReturned",
            description: $"Completed return for booking '{bookingCode}' (Late Fee: ${result.LateFee:N2}, Total: ${finalTotal:N2}, Maintenance: {sendToMaintenance}).",
            entityName: "Booking",
            entityId: id.ToString());

        TempData["SuccessMessage"] = result.LateFee > 0m
            ? $"Rental returned and booking completed. Late fee: ${result.LateFee:N2} | Total: ${finalTotal:N2}."
            : $"Rental returned and booking completed. Total: ${finalTotal:N2}.";

        return RedirectToAction(nameof(Index));
    }

    private static DateTime NormalizeToUtc(DateTime? input)
    {
        if (!input.HasValue)
        {
            return DateTime.UtcNow;
        }

        return input.Value.Kind switch
        {
            DateTimeKind.Utc => input.Value,
            DateTimeKind.Local => input.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(input.Value, DateTimeKind.Local).ToUniversalTime()
        };
    }

    private async Task PopulateSelectListsAsync(BookingCreateViewModel vm)
    {
        vm.Customers = await _db.Customers
            .OrderBy(c => c.FullName)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = $"{c.FullName} ({c.DriverLicenseNo})"
            })
            .ToListAsync();

        vm.Vehicles = await _db.Vehicles
            .Where(v => v.Status == VehicleStatus.Available || v.Id == vm.VehicleId)
            .OrderBy(v => v.Brand)
            .ThenBy(v => v.Model)
            .Select(v => new SelectListItem
            {
                Value = v.Id.ToString(),
                Text = $"{v.PlateNumber} - {v.Brand} {v.Model} (${v.DailyRate}/day)"
            })
            .ToListAsync();
    }
}