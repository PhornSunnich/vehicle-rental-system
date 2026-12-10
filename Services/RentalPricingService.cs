using VehicleRentalSystem.Models;

namespace VehicleRentalSystem.Services;

public record PriceBreakdown(
    int BillingDays,
    decimal BaseAmount,
    decimal ExtraFees,
    decimal DiscountAmount,
    decimal TotalAmount);

public class RentalPricingService
{
    public PriceBreakdown Calculate(
        Vehicle vehicle,
        DateTime pickupAt,
        DateTime expectedReturnAt,
        decimal extraFees = 0m,
        decimal discountAmount = 0m)
    {
        if (expectedReturnAt <= pickupAt)
            throw new ArgumentException("Expected return date/time must be after pickup date/time.");

        var totalHours = (expectedReturnAt - pickupAt).TotalHours;
        var billingDays = Math.Max(1, (int)Math.Ceiling(totalHours / 24.0));

        var baseAmount = Math.Round(billingDays * vehicle.DailyRate, 2, MidpointRounding.AwayFromZero);
        var cleanExtraFees = Math.Max(0m, extraFees);
        var cleanDiscount = Math.Max(0m, discountAmount);
        var totalAmount = Math.Max(0m, baseAmount + cleanExtraFees - cleanDiscount);

        return new PriceBreakdown(billingDays, baseAmount, cleanExtraFees, cleanDiscount, totalAmount);
    }
}