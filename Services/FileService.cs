
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AirportBooking.Enums;
using AirportBooking.Models;

namespace AirportBooking.Services;

public class FileService
{
    private readonly string dataFolder;

    public FileService(string dataFolder)
    {
        this.dataFolder = dataFolder;
        Directory.CreateDirectory(dataFolder);
    }

    private string GetPath(string fileName) => Path.Combine(dataFolder, fileName);


    public List<Passenger> LoadPassengers()
    {
        List<Passenger> passengers = new List<Passenger>();
        string path = GetPath("passengers.txt");

        if (!File.Exists(path))
            return passengers;

        foreach (string line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            try
            {
                string[] values = line.Split('|');

                passengers.Add(new Passenger
                {
                    Id = int.Parse(values[0]),
                    Name = values[1]
                });
            }
            catch (Exception)
            {
                Console.WriteLine("Skipped an invalid record in passengers.txt.");
            }
        }

        return passengers;
    }

    public void SavePassengers(List<Passenger> passengers)
    {
        List<string> lines = new List<string>();

        foreach (Passenger p in passengers)
            lines.Add(string.Join("|", p.Id, p.Name.Replace("|", " ")));

        File.WriteAllLines(GetPath("passengers.txt"), lines);
    }


    public List<Flight> LoadFlights()
    {
        List<Flight> flights = new List<Flight>();
        string path = GetPath("flights.txt");

        if (!File.Exists(path))
            return flights;

        foreach (string line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            try
            {
                string[] values = line.Split('|');

                flights.Add(new Flight
                {
                    Id = int.Parse(values[0]),
                    DepartureCountry = values[1],
                    DestinationCountry = values[2],
                    DepartureDate = DateTime.Parse(values[3], CultureInfo.InvariantCulture),
                    DepartureAirport = values[4],
                    ArrivalAirport = values[5],
                    BasePrice = decimal.Parse(values[6], CultureInfo.InvariantCulture)
                });
            }
            catch (Exception)
            {
                Console.WriteLine("Skipped an invalid record in flights.txt.");
            }
        }

        return flights;
    }

    public void SaveFlights(List<Flight> flights)
    {
        List<string> lines = new List<string>();

        foreach (Flight f in flights)
        {
            lines.Add(string.Join("|",
                f.Id,
                f.DepartureCountry,
                f.DestinationCountry,
                f.DepartureDate.ToString("O"),
                f.DepartureAirport,
                f.ArrivalAirport,
                f.BasePrice.ToString(CultureInfo.InvariantCulture)));
        }

        File.WriteAllLines(GetPath("flights.txt"), lines);
    }


    public List<Booking> LoadBookings()
    {
        List<Booking> bookings = new List<Booking>();
        string path = GetPath("bookings.txt");

        if (!File.Exists(path))
            return bookings;

        foreach (string line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            try
            {
                string[] values = line.Split('|');

                bookings.Add(new Booking
                {
                    Id = int.Parse(values[0]),
                    PassengerId = int.Parse(values[1]),
                    FlightId = int.Parse(values[2]),
                    Class = Enum.Parse<FlightClass>(values[3]),
                    Price = decimal.Parse(values[4], CultureInfo.InvariantCulture),
                    Status = Enum.Parse<BookingStatus>(values[5])
                });
            }
            catch (Exception)
            {
                Console.WriteLine("Skipped an invalid record in bookings.txt.");
            }
        }

        return bookings;
    }

    public void SaveBookings(List<Booking> bookings)
    {
        List<string> lines = new List<string>();

        foreach (Booking b in bookings)
        {
            lines.Add(string.Join("|",
                b.Id,
                b.PassengerId,
                b.FlightId,
                b.Class,
                b.Price.ToString(CultureInfo.InvariantCulture),
                b.Status));
        }

        File.WriteAllLines(GetPath("bookings.txt"), lines);
    }
}