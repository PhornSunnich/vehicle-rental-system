using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VehicleRentalSystem.Models;

public class Booking
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    [Display(Name = "Booking Code")]
    public string BookingCode { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    [Required]
    [Display(Name = "Vehicle")]
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    [Required]
    [Display(Name = "Pickup Date & Time")]
    public DateTime PickupAt { get; set; }

    [Required]
    [Display(Name = "Expected Return Date & Time")]
    public DateTime ExpectedReturnAt { get; set; }

    [Display(Name = "Actual Return Date & Time")]
    public DateTime? ActualReturnAt { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    [Display(Name = "Payment Status")]
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    [Column(TypeName = "numeric(12,2)")]
    [Display(Name = "Base Amount")]
    public decimal BaseAmount { get; set; }

    [Column(TypeName = "numeric(12,2)")]
    [Display(Name = "Extra Fees")]
    public decimal ExtraFees { get; set; }

    [Column(TypeName = "numeric(12,2)")]
    [Display(Name = "Discount")]
    public decimal DiscountAmount { get; set; }

    [Column(TypeName = "numeric(12,2)")]
    [Display(Name = "Total Amount")]
    public decimal TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}