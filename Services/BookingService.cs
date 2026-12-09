using System;
using System.Collections.Generic;
using System.Linq;
using AirportBooking.Enums;
using AirportBooking.Models;

namespace AirportBooking.Services;

public class BookingService
{
    private readonly FileService fileService;
    private readonly FlightService flightService;
    private readonly PassengerService passengerService;

    public BookingService(
        FileService fileService,
        FlightService flightService,
        PassengerService passengerService)
    {
        this.fileService = fileService;
        this.flightService = flightService;
        this.passengerService = passengerService;
    }

    //returns the new booking, or null with the reason in "error"
    public Booking? BookFlight(int passengerId, int flightId,
        FlightClass flightClass, out string error)
    {
        error = string.Empty;

        Flight? flight = flightService.GetFlightById(flightId);

        if (flight == null)
        {
            error = "Flight not found.";
            return null;
        }

        if (flight.DepartureDate.Date < DateTime.Today)
        {
            error = "This flight has already departed.";
            return null;
        }

        List<Booking> bookings = fileService.LoadBookings();

        bool alreadyBooked = bookings.Any(b =>
            b.PassengerId == passengerId &&
            b.FlightId == flightId &&
            b.Status == BookingStatus.Active);

        if (alreadyBooked)
        {
            error = "You already have an active booking on this flight.";
            return null;
        }

        Booking booking = new Booking
        {
            Id = bookings.Count == 0 ? 1 : bookings.Max(b => b.Id) + 1,
            PassengerId = passengerId,
            FlightId = flightId,
            Class = flightClass,
            Price = flight.GetPrice(flightClass),
            Status = BookingStatus.Active
        };

        bookings.Add(booking);
        fileService.SaveBookings(bookings);

        return booking;
    }

    public List<Booking> GetPassengerBookings(int passengerId)
    {
        return fileService.LoadBookings()
            .Where(b => b.PassengerId == passengerId && b.Status == BookingStatus.Active).ToList();
    }

    public bool CancelBooking(int bookingId, int passengerId, out string error)
    {
        error = string.Empty;

        List<Booking> bookings = fileService.LoadBookings();
        Booking? booking = FindActiveBooking(bookings, bookingId, passengerId);

        if (booking == null)
        {
            error = "Active booking not found.";
            return false;
        }

        if (HasDeparted(booking.FlightId))
        {
            error = "This flight has already departed.";
            return false;
        }

        booking.Status = BookingStatus.Cancelled;
        fileService.SaveBookings(bookings);
        return true;
    }

    public bool ModifyBooking(int bookingId, int passengerId,
        int newFlightId, FlightClass newClass, out string error)
    {
        error = string.Empty;

        List<Booking> bookings = fileService.LoadBookings();
        Booking? booking = FindActiveBooking(bookings, bookingId, passengerId);

        if (booking == null)
        {
            error = "Active booking not found.";
            return false;
        }

        if (HasDeparted(booking.FlightId))
        {
            error = "Your current flight has already departed.";
            return false;
        }

        Flight? newFlight = flightService.GetFlightById(newFlightId);

        if (newFlight == null)
        {
            error = "New flight not found.";
            return false;
        }

        if (newFlight.DepartureDate.Date < DateTime.Today)
        {
            error = "The new flight has already departed.";
            return false;
        }

        bool duplicate = bookings.Any(b =>
            b.Id != bookingId &&
            b.PassengerId == passengerId &&
            b.FlightId == newFlightId &&
            b.Status == BookingStatus.Active);

        if (duplicate)
        {
            error = "You already have an active booking on that flight.";
            return false;
        }

        booking.FlightId = newFlightId;
        booking.Class = newClass;
        booking.Price = newFlight.GetPrice(newClass);

        fileService.SaveBookings(bookings);
        return true;
    }

    public List<Booking> FilterBookings(
        int? flightId = null,
        decimal? maxPrice = null,
        string? departureCountry = null,
        string? destinationCountry = null,
        DateTime? departureDate = null,
        string? departureAirport = null,
        string? arrivalAirport = null,
        string? passengerName = null,
        int? passengerId = null,
        FlightClass? flightClass = null)
    {
        // Join bookings with their flight and passenger
        var result =
            from booking in fileService.LoadBookings()
            join flight in flightService.GetAllFlights()
                on booking.FlightId equals flight.Id
            join passenger in passengerService.GetAll()
                on booking.PassengerId equals passenger.Id
            select new { booking, flight, passenger };

        if (flightId.HasValue)
            result = result.Where(x => x.flight.Id == flightId.Value);

        if (maxPrice.HasValue)
            result = result.Where(x => x.booking.Price <= maxPrice.Value);

        if (!string.IsNullOrWhiteSpace(departureCountry))
            result = result.Where(x => x.flight.DepartureCountry.Equals(
                departureCountry, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(destinationCountry))
            result = result.Where(x => x.flight.DestinationCountry.Equals(
                destinationCountry, StringComparison.OrdinalIgnoreCase));

        if (departureDate.HasValue)
            result = result.Where(x => x.flight.DepartureDate.Date == departureDate.Value.Date);

        if (!string.IsNullOrWhiteSpace(departureAirport))
            result = result.Where(x => x.flight.DepartureAirport.Contains(
                departureAirport, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(arrivalAirport))
            result = result.Where(x => x.flight.ArrivalAirport.Contains(
                arrivalAirport, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(passengerName))
            result = result.Where(x => x.passenger.Name.Contains(
                passengerName, StringComparison.OrdinalIgnoreCase));

        if (passengerId.HasValue)
            result = result.Where(x => x.passenger.Id == passengerId.Value);

        if (flightClass.HasValue)
            result = result.Where(x => x.booking.Class == flightClass.Value);

        return result.Select(x => x.booking).ToList();
    }


    private Booking? FindActiveBooking(List<Booking> bookings, int bookingId, int passengerId)
    {
        return bookings.FirstOrDefault(b =>
            b.Id == bookingId &&
            b.PassengerId == passengerId &&
            b.Status == BookingStatus.Active);
    }

    private bool HasDeparted(int flightId)
    {
        Flight? flight = flightService.GetFlightById(flightId);
        return flight != null && flight.DepartureDate.Date < DateTime.Today;
    }
}