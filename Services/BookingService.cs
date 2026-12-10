using Microsoft.EntityFrameworkCore;
using VehicleRentalSystem.Data;
using VehicleRentalSystem.Models;

namespace VehicleRentalSystem.Services;

public class BookingService
{
    private readonly AppDbContext _db;
    private readonly RentalPricingService _pricingService;

    public BookingService(AppDbContext db, RentalPricingService pricingService)
    {
        _db = db;
        _pricingService = pricingService;
    }

    public async Task<(bool Ok, string Error, Booking? Booking)> CreateBookingAsync(
        int customerId,
        int vehicleId,
        DateTime pickupAt,
        DateTime expectedReturnAt,
        decimal extraFees,
        decimal discountAmount)
    {
        var pickupUtc = ToUtc(pickupAt);
        var returnUtc = ToUtc(expectedReturnAt);

        var vehicle = await _db.Vehicles.FindAsync(vehicleId);
        if (vehicle is null)
            return (false, "Selected vehicle was not found.", null);

        if (vehicle.Status == VehicleStatus.Maintenance)
            return (false, "Selected vehicle is currently under maintenance.", null);

        var customerExists = await _db.Customers.AnyAsync(c => c.Id == customerId);
        if (!customerExists)
            return (false, "Selected customer was not found.", null);

        bool hasOverlap = await _db.Bookings.AnyAsync(b =>
            b.VehicleId == vehicleId &&
            b.Status != BookingStatus.Cancelled &&
            b.Status != BookingStatus.Completed &&
            pickupUtc < b.ExpectedReturnAt &&
            returnUtc > b.PickupAt);

        if (hasOverlap)
            return (false, "Vehicle already has a booking overlapping this date/time range.", null);

        PriceBreakdown breakdown;
        try
        {
            breakdown = _pricingService.Calculate(
                vehicle,
                pickupUtc,
                returnUtc,
                extraFees,
                discountAmount);
        }
        catch (ArgumentException ex)
        {
            return (false, ex.Message, null);
        }

        string bookingCode;
        do
        {
            bookingCode = $"BK-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        } while (await _db.Bookings.AnyAsync(b => b.BookingCode == bookingCode));

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var booking = new Booking
        {
            BookingCode = bookingCode,
            CustomerId = customerId,
            VehicleId = vehicleId,
            PickupAt = pickupUtc,
            ExpectedReturnAt = returnUtc,
            Status = BookingStatus.Confirmed,
            PaymentStatus = PaymentStatus.Unpaid,
            BaseAmount = breakdown.BaseAmount,
            ExtraFees = breakdown.ExtraFees,
            DiscountAmount = breakdown.DiscountAmount,
            TotalAmount = breakdown.TotalAmount,
            CreatedAt = DateTime.UtcNow
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return (true, string.Empty, booking);
    }

    public async Task<(bool Ok, string Error)> PickupAsync(int bookingId)
    {
        var booking = await _db.Bookings
            .Include(b => b.Vehicle)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking is null)
            return (false, "Booking not found.");

        if (booking.Status != BookingStatus.Confirmed && booking.Status != BookingStatus.Pending)
            return (false, $"Cannot start pickup for a booking with status '{booking.Status}'.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        booking.Status = BookingStatus.Active;
        booking.Vehicle.Status = VehicleStatus.Rented;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return (true, string.Empty);
    }

    public async Task<(bool Ok, string Error, decimal LateFee)> SettleReturnAsync(
        int bookingId,
        DateTime actualReturnAt,
        decimal additionalDamageOrFees = 0m,
        bool sendToMaintenance = false)
    {
        var booking = await _db.Bookings
            .Include(b => b.Vehicle)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking is null)
            return (false, "Booking not found.", 0m);

        if (booking.Status != BookingStatus.Active && booking.Status != BookingStatus.Confirmed)
            return (false, $"Cannot return a booking with status '{booking.Status}'.", 0m);

        var actualUtc = ToUtc(actualReturnAt);
        var pickupUtc = ToUtc(booking.PickupAt);
        var expectedReturnUtc = ToUtc(booking.ExpectedReturnAt);

        if (actualUtc < pickupUtc)
            return (false, "Actual return time cannot be earlier than pickup time.", 0m);

        decimal lateFee = 0m;
        if (actualUtc > expectedReturnUtc)
        {
            var overdueHours = (actualUtc - expectedReturnUtc).TotalHours;
            var overdueUnits = Math.Max(1, (int)Math.Ceiling(overdueHours));

            var hourlyRate = booking.Vehicle.HourlyRate.HasValue && booking.Vehicle.HourlyRate.Value > 0
                ? booking.Vehicle.HourlyRate.Value
                : Math.Round(booking.Vehicle.DailyRate * 0.10m, 2, MidpointRounding.AwayFromZero);

            lateFee = Math.Round(overdueUnits * hourlyRate, 2, MidpointRounding.AwayFromZero);
        }

        var cleanDamageOrFees = Math.Max(0m, additionalDamageOrFees);
        var totalAddedFees = lateFee + cleanDamageOrFees;

        await using var tx = await _db.Database.BeginTransactionAsync();

        booking.ActualReturnAt = actualUtc;
        booking.ExtraFees += totalAddedFees;
        booking.TotalAmount = Math.Max(0m, booking.BaseAmount + booking.ExtraFees - booking.DiscountAmount);
        booking.Status = BookingStatus.Completed;
        booking.PaymentStatus = PaymentStatus.Paid;

        booking.Vehicle.Status = sendToMaintenance
            ? VehicleStatus.Maintenance
            : VehicleStatus.Available;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return (true, string.Empty, lateFee);
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
        };
}