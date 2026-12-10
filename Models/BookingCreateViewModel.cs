using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VehicleRentalSystem.Models;

public class BookingCreateViewModel
{
    [Display(Name = "Customer")]
    [Required(ErrorMessage = "Please select a customer.")]
    public int CustomerId { get; set; }

    [Display(Name = "Vehicle")]
    [Required(ErrorMessage = "Please select a vehicle.")]
    public int VehicleId { get; set; }

    [Display(Name = "Pickup Date & Time")]
    [Required]
    public DateTime PickupAt { get; set; } = DateTime.Today.AddDays(1).AddHours(9);

    [Display(Name = "Expected Return Date & Time")]
    [Required]
    public DateTime ExpectedReturnAt { get; set; } = DateTime.Today.AddDays(3).AddHours(9);

    [Display(Name = "Extra Fees ($)")]
    [Range(0, 100000)]
    public decimal ExtraFees { get; set; }

    [Display(Name = "Discount Amount ($)")]
    [Range(0, 100000)]
    public decimal DiscountAmount { get; set; }

    public int? PreviewBillingDays { get; set; }
    public decimal? PreviewBaseAmount { get; set; }
    public decimal? PreviewTotal { get; set; }

    public List<SelectListItem> Customers { get; set; } = new();
    public List<SelectListItem> Vehicles { get; set; } = new();
}