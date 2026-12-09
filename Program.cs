using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AirportBooking.Enums;
using AirportBooking.Models;
using AirportBooking.Services;

namespace AirportBooking;

public class Program
{
    static FileService fileService = null!;
    static PassengerService passengerService = null!;
    static FlightService flightService = null!;
    static BookingService bookingService = null!;
    static ValidationService validationService = null!;
    static CsvImportService csvImportService = null!;

    static void Main(string[] args)
    {
        string dataFolder = Path.Combine(FindProjectFolder(), "Data");

        fileService = new FileService(dataFolder);
        passengerService = new PassengerService(fileService);
        flightService = new FlightService(fileService);
        bookingService = new BookingService(fileService, flightService, passengerService);
        validationService = new ValidationService();
        csvImportService = new CsvImportService(validationService);

        Console.WriteLine($"Using data folder: {dataFolder}");

        while (true)
        {
            Console.WriteLine("\n===== AIRPORT TICKET BOOKING =====");
            Console.WriteLine("1. Passenger");
            Console.WriteLine("2. Manager");
            Console.WriteLine("3. Exit");
            Console.Write("Choose: ");

            switch (Console.ReadLine())
            {
                case "1": PassengerMenu(); break;
                case "2": ManagerMenu(); break;
                case "3": return;
                default: Console.WriteLine("Invalid option."); break;
            }
        }
    }

    static string FindProjectFolder()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);

        while (folder != null)
        {
            if (folder.GetFiles("*.csproj").Length > 0)
                return folder.FullName;

            folder = folder.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    // =====================================================
    // PASSENGER

    static void PassengerMenu()
    {
        int passengerId = ReadPositiveInt("Passenger ID: ");

        Passenger? passenger = passengerService.GetById(passengerId);

        if (passenger == null)
        {
            string name = ReadRequiredString("New passenger. Enter your name: ");
            passenger = passengerService.Register(passengerId, name);
            Console.WriteLine("Registered successfully!");
        }
        else
        {
            Console.WriteLine($"Welcome back, {passenger.Name}!");
        }

        while (true)
        {
            Console.WriteLine("\n===== PASSENGER MENU =====");
            Console.WriteLine("1. Search available flights");
            Console.WriteLine("2. Book a flight");
            Console.WriteLine("3. View my bookings");
            Console.WriteLine("4. Modify a booking");
            Console.WriteLine("5. Cancel a booking");
            Console.WriteLine("6. Back");
            Console.Write("Choose: ");

            switch (Console.ReadLine())
            {
                case "1": SearchFlights(); break;
                case "2": BookFlight(passenger.Id); break;
                case "3": DisplayBookings(bookingService.GetPassengerBookings(passenger.Id)); break;
                case "4": ModifyBooking(passenger.Id); break;
                case "5": CancelBooking(passenger.Id); break;
                case "6": return;
                default: Console.WriteLine("Invalid option."); break;
            }
        }
    }

    static List<Flight>? SearchFlights(bool requireRoute = false)
    {
        string? departure;
        string? destination;

        if (requireRoute)
        {
            Console.WriteLine("(Countries are required. Press Enter to skip the other parameters)");
            departure = ReadRequiredString("Departure country: ");
            destination = ReadRequiredString("Destination country: ");
        }
        else
        {
            Console.WriteLine("(Press Enter to skip any search parameter)");

            Console.Write("Departure country: ");
            departure = ReadOptionalString();

            Console.Write("Destination country: ");
            destination = ReadOptionalString();
        }

        if (!TryReadOptionalDate(out DateTime? date))
            return null;

        Console.Write("Departure airport: ");
        string? departureAirport = ReadOptionalString();

        Console.Write("Arrival airport: ");
        string? arrivalAirport = ReadOptionalString();

        Console.Write("Maximum price: ");
        decimal? maxPrice = ReadOptionalDecimal();

        FlightClass? flightClass = ReadOptionalClass();

        List<Flight> results = flightService.SearchFlights(
            departure, destination, date, departureAirport,
            arrivalAirport, maxPrice, flightClass);

        DisplayFlights(results, flightClass);
        return results;
    }

    static void BookFlight(int passengerId)
    {
        Console.WriteLine("First, search for the flight you want:");

        List<Flight>? results = SearchFlights(requireRoute: true);

        if (results == null || results.Count == 0)
            return;

        int flightId = ReadPositiveInt("\nFlight ID to book: ");

        if (!results.Any(f => f.Id == flightId))
        {
            Console.WriteLine("Please choose a flight ID from the search results.");
            return;
        }

        FlightClass? flightClass = ReadRequiredClass();

        if (!flightClass.HasValue)
            return;

        Booking? booking = bookingService.BookFlight(
            passengerId, flightId, flightClass.Value, out string error);

        if (booking == null)
        {
            Console.WriteLine($"Could not book: {error}");
            return;
        }

        Console.WriteLine(
            $"Booking completed! Booking ID: {booking.Id}, " +
            $"Class: {booking.Class}, Price: {booking.Price:F2}");
    }

    static void ModifyBooking(int passengerId)
    {
        List<Booking> mine = bookingService.GetPassengerBookings(passengerId);
        DisplayBookings(mine);

        if (mine.Count == 0)
            return;

        int bookingId = ReadPositiveInt("\nBooking ID to modify: ");

        if (!mine.Any(b => b.Id == bookingId))
        {
            Console.WriteLine("Booking not found.");
            return;
        }

        Console.WriteLine("Choose the new flight:");
        List<Flight>? results = SearchFlights(requireRoute: true);

        if (results == null || results.Count == 0)
            return;

        int newFlightId = ReadPositiveInt("\nNew flight ID: ");

        if (!results.Any(f => f.Id == newFlightId))
        {
            Console.WriteLine("Please choose a flight ID from the search results.");
            return;
        }

        FlightClass? newClass = ReadRequiredClass();

        if (!newClass.HasValue)
            return;

        bool success = bookingService.ModifyBooking(
            bookingId, passengerId, newFlightId, newClass.Value, out string error);

        Console.WriteLine(success ? "Booking updated!" : $"Could not update: {error}");
    }

    static void CancelBooking(int passengerId)
    {
        List<Booking> mine = bookingService.GetPassengerBookings(passengerId);
        DisplayBookings(mine);

        if (mine.Count == 0)
            return;

        int bookingId = ReadPositiveInt("\nBooking ID to cancel: ");

        bool success = bookingService.CancelBooking(bookingId, passengerId, out string error);

        Console.WriteLine(success ? "Booking cancelled!" : $"Could not cancel: {error}");
    }

    // =====================================================
    // MANAGER

    static void ManagerMenu()
    {
        while (true)
        {
            Console.WriteLine("\n===== MANAGER MENU =====");
            Console.WriteLine("1. View all flights");
            Console.WriteLine("2. Filter bookings");
            Console.WriteLine("3. Import flights from CSV");
            Console.WriteLine("4. Show flight validation rules");
            Console.WriteLine("5. Back");
            Console.Write("Choose: ");

            switch (Console.ReadLine())
            {
                case "1": DisplayFlights(flightService.GetAllFlights()); break;
                case "2": FilterBookings(); break;
                case "3": ImportFlights(); break;
                case "4": validationService.DisplayValidationRules(); break;
                case "5": return;
                default: Console.WriteLine("Invalid option."); break;
            }
        }
    }

    static void FilterBookings()
    {
        Console.WriteLine("(Press Enter to skip any filter)");

        Console.Write("Flight ID: ");
        int? flightId = ReadOptionalInt();

        Console.Write("Maximum price: ");
        decimal? maxPrice = ReadOptionalDecimal();

        Console.Write("Departure country: ");
        string? departure = ReadOptionalString();

        Console.Write("Destination country: ");
        string? destination = ReadOptionalString();

        if (!TryReadOptionalDate(out DateTime? date))
            return;

        Console.Write("Departure airport: ");
        string? departureAirport = ReadOptionalString();

        Console.Write("Arrival airport: ");
        string? arrivalAirport = ReadOptionalString();

        Console.Write("Passenger name: ");
        string? passengerName = ReadOptionalString();

        Console.Write("Passenger ID: ");
        int? passengerId = ReadOptionalInt();

        FlightClass? flightClass = ReadOptionalClass();

        List<Booking> results = bookingService.FilterBookings(
            flightId, maxPrice, departure, destination, date,
            departureAirport, arrivalAirport, passengerName,
            passengerId, flightClass);

        DisplayBookings(results);
    }

    static void ImportFlights()
    {
        Console.Write("CSV file path: ");
        string path = (Console.ReadLine() ?? "").Trim().Trim('"');

        List<Flight> flights = csvImportService.ImportFlights(path, out List<string> errors);

        Console.WriteLine($"\nValid flights: {flights.Count}");
        Console.WriteLine($"Errors: {errors.Count}");

        foreach (string error in errors)
            Console.WriteLine("  " + error);

        if (flights.Count > 0)
        {
            Console.Write("\nImport the valid flights? (y/n): ");

            if (Console.ReadLine()?.Trim().ToLower() == "y")
            {
                int added = flightService.AddFlights(flights);
                Console.WriteLine(
                    $"{added} flight(s) imported, {flights.Count - added} duplicate(s) skipped.");
            }
        }
    }

    // =====================================================

    static void DisplayFlights(List<Flight> flights, FlightClass? flightClass = null)
    {
        if (flights.Count == 0)
        {
            Console.WriteLine("No flights found.");
            return;
        }

        foreach (Flight flight in flights)
        {
            Console.WriteLine("\n--------------------");
            Console.WriteLine($"Flight ID: {flight.Id}");
            Console.WriteLine($"From: {flight.DepartureCountry} ({flight.DepartureAirport})");
            Console.WriteLine($"To:   {flight.DestinationCountry} ({flight.ArrivalAirport})");
            Console.WriteLine($"Date: {flight.DepartureDate:yyyy-MM-dd}");

            if (flightClass.HasValue)
            {
                Console.WriteLine($"{flightClass.Value} price: {flight.GetPrice(flightClass.Value):F2}");
            }
            else
            {
                Console.WriteLine(
                    $"Economy: {flight.GetPrice(FlightClass.Economy):F2} | " +
                    $"Business: {flight.GetPrice(FlightClass.Business):F2} | " +
                    $"First Class: {flight.GetPrice(FlightClass.FirstClass):F2}");
            }
        }
    }

    static void DisplayBookings(List<Booking> bookings)
    {
        if (bookings.Count == 0)
        {
            Console.WriteLine("No bookings found.");
            return;
        }

        List<Flight> flights = flightService.GetAllFlights();
        List<Passenger> passengers = passengerService.GetAll();

        foreach (Booking booking in bookings)
        {
            Flight? flight = flights.FirstOrDefault(f => f.Id == booking.FlightId);
            Passenger? passenger = passengers.FirstOrDefault(p => p.Id == booking.PassengerId);

            Console.WriteLine("\n--------------------");
            Console.WriteLine($"Booking ID: {booking.Id}");
            Console.WriteLine($"Passenger: {passenger?.Name ?? "Unknown"} (ID {booking.PassengerId})");

            if (flight != null)
            {
                Console.WriteLine($"Flight {flight.Id}: " +
                    $"{flight.DepartureCountry} ({flight.DepartureAirport}) -> " +
                    $"{flight.DestinationCountry} ({flight.ArrivalAirport})");
                Console.WriteLine($"Date: {flight.DepartureDate:yyyy-MM-dd}");
            }

            Console.WriteLine($"Class: {booking.Class}");
            Console.WriteLine($"Price: {booking.Price:F2}");
            Console.WriteLine($"Status: {booking.Status}");
        }
    }

    // INPUT HELPERS 
  

    static int ReadPositiveInt(string message)
    {
        while (true)
        {
            Console.Write(message);

            if (int.TryParse(Console.ReadLine(), out int value) && value > 0)
                return value;

            Console.WriteLine("Enter a whole number greater than 0.");
        }
    }

    static string ReadRequiredString(string message, int maxLength = 50)
    {
        while (true)
        {
            Console.Write(message);
            string? value = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(value))
            {
                Console.WriteLine("This field cannot be empty.");
                continue;
            }

            if (value.Trim().Length > maxLength)
            {
                Console.WriteLine($"Maximum {maxLength} characters.");
                continue;
            }

            return value.Trim();
        }
    }

    static string? ReadOptionalString()
    {
        string? value = Console.ReadLine();
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    static int? ReadOptionalInt()
    {
        string? input = ReadOptionalString();

        if (input == null)
            return null;

        if (int.TryParse(input, out int value) && value > 0)
            return value;

        Console.WriteLine("Invalid number, filter ignored.");
        return null;
    }

    static decimal? ReadOptionalDecimal()
    {
        string? input = ReadOptionalString();

        if (input == null)
            return null;

        if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture,
                out decimal value) && value >= 0)
            return value;

        Console.WriteLine("Invalid price, filter ignored.");
        return null;
    }

    static bool TryReadOptionalDate(out DateTime? date)
    {
        date = null;

        Console.Write("Departure date (yyyy-MM-dd): ");
        string? input = ReadOptionalString();

        if (input == null)
            return true;

        if (DateTime.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime parsed))
        {
            date = parsed;
            return true;
        }

        Console.WriteLine("Invalid date. Use yyyy-MM-dd.");
        return false;
    }

    static FlightClass? ReadOptionalClass()
    {
        Console.WriteLine("Class: 1. Economy  2. Business  3. First Class");
        Console.Write("Choose class (Enter to skip): ");

        string? input = ReadOptionalString();

        if (input == null)
            return null;

        if (int.TryParse(input, out int value) && Enum.IsDefined(typeof(FlightClass), value))
            return (FlightClass)value;

        Console.WriteLine("Invalid class.");
        return null;
    }

    static FlightClass ReadRequiredClass()
    {
        while (true)
        {
            FlightClass? flightClass = ReadOptionalClass();

            if (flightClass.HasValue)
                return flightClass.Value;

            Console.WriteLine("A valid flight class is required. Please try again.");
        }
    }
}