using System.ComponentModel.DataAnnotations;

namespace VehicleRentalSystem.Models;

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(120)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [StringLength(30)]
    [Phone]
    public string Phone { get; set; } = string.Empty;

    [StringLength(120)]
    [EmailAddress]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Driver license number is required.")]
    [StringLength(50)]
    [Display(Name = "Driver License No.")]
    public string DriverLicenseNo { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "National ID No.")]
    public string? NationalIdNo { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}