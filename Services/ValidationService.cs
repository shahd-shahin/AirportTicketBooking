using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using AirportBooking.Attributes;
using AirportBooking.Models;

namespace AirportBooking.Services;

public class ValidationService
{
    public List<string> ValidateFlight(Flight flight)
    {
        List<ValidationResult> results = new List<ValidationResult>();

        Validator.TryValidateObject(
            flight,
            new ValidationContext(flight),
            results,
            true); 

        return results
            .Select(r => r.ErrorMessage ?? "Invalid value.")
            .ToList();
    }

    public void DisplayValidationRules()
    {
        Console.WriteLine("\n===== FLIGHT VALIDATION RULES =====");

        foreach (PropertyInfo property in typeof(Flight).GetProperties())
        {
            if (property.Name == "Id")
                continue; 

            Console.WriteLine($"\n{SplitName(property.Name)}:");
            Console.WriteLine($"  Type: {GetTypeName(property.PropertyType)}");

            List<string> constraints = new List<string>();

            bool isRequired =
    property.GetCustomAttribute<RequiredAttribute>() != null;

            if (isRequired)
                constraints.Add("Required");

            if (isRequired)
                constraints.Add("Required");

            foreach (ValidationAttribute attribute in
                     property.GetCustomAttributes<ValidationAttribute>())
            {
                switch (attribute)
                {
                    case RangeAttribute range:
                        constraints.Add($"Allowed Range ({range.Minimum} -> {range.Maximum})");
                        break;
                    case StringLengthAttribute length:
                        constraints.Add($"Max Length {length.MaximumLength}");
                        break;
                    case RegularExpressionAttribute:
                        constraints.Add("Letters, numbers, spaces and . ' - only");
                        break;
                    case FutureDateAttribute:
                        constraints.Add("Allowed Range (today -> future)");
                        break;
                }
            }
            if (typeof(IValidatableObject).IsAssignableFrom(typeof(Flight)))
            {
                constraints.Add("Departure and Arrival Airports must be different");
            }
            if (constraints.Count == 0)
                constraints.Add("None");

            Console.WriteLine($"  Constraint: {string.Join(", ", constraints)}");
        }
    }

    private string GetTypeName(Type type)
    {
        if (type == typeof(string)) return "Free Text";
        if (type == typeof(DateTime)) return "Date Time";
        if (type == typeof(decimal) || type == typeof(int)) return "Number";
        return type.Name;
    }

    private string SplitName(string name)
    {
        return Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ");
    }
}