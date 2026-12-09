using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AirportBooking.Models;

namespace AirportBooking.Services;

public class CsvImportService
{
    private readonly ValidationService validationService;

    public CsvImportService(ValidationService validationService)
    {
        this.validationService = validationService;
    }

    //return the valid flights; every problem found goes into "errors" with its row number.
    public List<Flight> ImportFlights(string filePath, out List<string> errors)
    {
        errors = new List<string>();
        List<Flight> validFlights = new List<Flight>();

        if (!File.Exists(filePath))
        {
            errors.Add("CSV file not found.");
            return validFlights;
        }

        string[] lines = File.ReadAllLines(filePath);

        if (lines.Length <= 1)
        {
            errors.Add("No flight records found.");
            return validFlights;
        }

        for (int i = 1; i < lines.Length; i++) //line 0 is the header
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
                continue;

            int row = i + 1; //matches the line number in the file
            string[] values = lines[i].Split(',');

            if (values.Length != 6)
            {
                errors.Add($"Row {row}: Expected 6 columns but found {values.Length}.");
                continue;
            }

            bool validDate = DateTime.TryParseExact(
                values[2].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime date);

            bool validPrice = decimal.TryParse(
                values[5].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture,
                out decimal price);

            if (!validDate)
                errors.Add($"Row {row}: Departure Date must be in yyyy-MM-dd format.");

            if (!validPrice)
                errors.Add($"Row {row}: Base Price must be a number.");

            if (!validDate || !validPrice)
                continue;

            Flight flight = new Flight
            {
                DepartureCountry = values[0].Trim(),
                DestinationCountry = values[1].Trim(),
                DepartureDate = date,
                DepartureAirport = values[3].Trim(),
                ArrivalAirport = values[4].Trim(),
                BasePrice = price
            };

            List<string> flightErrors = validationService.ValidateFlight(flight);

            if (flightErrors.Count > 0)
            {
                foreach (string error in flightErrors)
                    errors.Add($"Row {row}: {error}");
            }
            else
            {
                validFlights.Add(flight);
            }
        }

        return validFlights;
    }
}