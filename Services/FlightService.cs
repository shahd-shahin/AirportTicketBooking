using System;
using System.Collections.Generic;
using System.Linq;
using AirportBooking.Enums;
using AirportBooking.Models;

namespace AirportBooking.Services;

public class FlightService
{
    private readonly FileService fileService;

    public FlightService(FileService fileService)
    {
        this.fileService = fileService;
    }

    //every flight in the file (used by the manager and for display)
    public List<Flight> GetAllFlights() => fileService.LoadFlights();

    //only flights that have not departed yet (by passengers)
    public List<Flight> GetAvailableFlights() =>
        GetAllFlights().Where(f => f.DepartureDate.Date >= DateTime.Today).ToList();

    public Flight? GetFlightById(int id) =>
        GetAllFlights().FirstOrDefault(f => f.Id == id);

    public List<Flight> SearchFlights(
        string? departureCountry = null,
        string? destinationCountry = null,
        DateTime? departureDate = null,
        string? departureAirport = null,
        string? arrivalAirport = null,
        decimal? maxPrice = null,
        FlightClass? flightClass = null)
    {
        var result = GetAvailableFlights().AsEnumerable();

        if (!string.IsNullOrWhiteSpace(departureCountry))
            result = result.Where(f => f.DepartureCountry.Equals(
                departureCountry, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(destinationCountry))
            result = result.Where(f => f.DestinationCountry.Equals(
                destinationCountry, StringComparison.OrdinalIgnoreCase));

        if (departureDate.HasValue)
            result = result.Where(f => f.DepartureDate.Date == departureDate.Value.Date);

        if (!string.IsNullOrWhiteSpace(departureAirport))
            result = result.Where(f => f.DepartureAirport.Contains(
                departureAirport, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(arrivalAirport))
            result = result.Where(f => f.ArrivalAirport.Contains(
                arrivalAirport, StringComparison.OrdinalIgnoreCase));

        if (maxPrice.HasValue)
        {
            FlightClass cls = flightClass ?? FlightClass.Economy;
            result = result.Where(f => f.GetPrice(cls) <= maxPrice.Value);
        }

        return result.ToList();
    }

    public int AddFlights(List<Flight> newFlights)
    {
        List<Flight> flights = GetAllFlights();
        int nextId = flights.Count == 0 ? 1 : flights.Max(f => f.Id) + 1;
        int added = 0;

        foreach (Flight flight in newFlights)
        {
            bool exists = flights.Any(f =>
                f.DepartureCountry.Equals(flight.DepartureCountry, StringComparison.OrdinalIgnoreCase) &&
                f.DestinationCountry.Equals(flight.DestinationCountry, StringComparison.OrdinalIgnoreCase) &&
                f.DepartureAirport.Equals(flight.DepartureAirport, StringComparison.OrdinalIgnoreCase) &&
                f.ArrivalAirport.Equals(flight.ArrivalAirport, StringComparison.OrdinalIgnoreCase) &&
                f.DepartureDate.Date == flight.DepartureDate.Date);

            if (exists)
                continue;

            flight.Id = nextId++;
            flights.Add(flight);
            added++;
        }

        fileService.SaveFlights(flights);
        return added;
    }
}