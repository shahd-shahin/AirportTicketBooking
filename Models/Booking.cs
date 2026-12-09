using AirportBooking.Enums;

namespace AirportBooking.Models;

public class Booking
{
    public int Id { get; set; }
    public int PassengerId { get; set; }
    public int FlightId { get; set; }
    public FlightClass Class { get; set; }
    public decimal Price { get; set; }
    public BookingStatus Status { get; set; }
}