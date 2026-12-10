namespace VehicleRentalSystem.Models;

public enum VehicleType
{
    Car = 1,
    Motorcycle = 2
}

public enum VehicleStatus
{
    Available = 1,
    Rented = 2,
    Maintenance = 3
}

public enum BookingStatus
{
    Pending = 1,
    Confirmed = 2,
    Active = 3,
    Completed = 4,
    Cancelled = 5
}

public enum PaymentStatus
{
    Unpaid = 1,
    Partial = 2,
    Paid = 3
}