using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VehicleRentalSystem.Models;

public class Vehicle
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Plate number is required.")]
    [StringLength(30)]
    [Display(Name = "Plate Number")]
    public string PlateNumber { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Vehicle Type")]
    public VehicleType VehicleType { get; set; }

    [Required(ErrorMessage = "Brand is required.")]
    [StringLength(60)]
    public string Brand { get; set; } = string.Empty;

    [Required(ErrorMessage = "Model is required.")]
    [StringLength(60)]
    public string Model { get; set; } = string.Empty;

    [Range(1980, 2030)]
    public int Year { get; set; } = DateTime.Now.Year;

    [Column(TypeName = "numeric(12,2)")]
    [Range(0.01, 100000)]
    [Display(Name = "Daily Rate")]
    public decimal DailyRate { get; set; }

    [Column(TypeName = "numeric(12,2)")]
    [Range(0, 100000)]
    [Display(Name = "Hourly Rate")]
    public decimal? HourlyRate { get; set; }

    [Display(Name = "Status")]
    public VehicleStatus Status { get; set; } = VehicleStatus.Available;

    [Range(1, 60)]
    [Display(Name = "Seats (Car)")]
    public int? SeatCount { get; set; }

    [Range(50, 5000)]
    [Display(Name = "Engine CC (Motorcycle)")]
    public int? EngineCc { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}