using System.ComponentModel.DataAnnotations;

namespace VehicleRentalSystem.Models;

public class ReturnBookingViewModel
{
    public int BookingId { get; set; }
    public string BookingCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string VehicleSummary { get; set; } = string.Empty;
    public DateTime ExpectedReturnAt { get; set; }
    public decimal CurrentTotal { get; set; }

    [Required]
    [Display(Name = "Actual Return Date & Time")]
    public DateTime ActualReturnAt { get; set; } = DateTime.Now;

    [Range(0, 100000)]
    [Display(Name = "Additional Fees (Damage / Cleaning)")]
    public decimal AdditionalFees { get; set; }

    [Display(Name = "Flag Vehicle for Maintenance")]
    public bool SendToMaintenance { get; set; }
}