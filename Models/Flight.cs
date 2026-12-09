using System;
using System.ComponentModel.DataAnnotations;
using AirportBooking.Attributes;
using AirportBooking.Enums;
using System.Collections.Generic;

namespace AirportBooking.Models;

public class Flight : IValidatableObject
{
    public int Id { get; set; } 

    private const string TextPattern = @"^[\p{L}0-9 .'\-]+$";
    private const string TextMessage =
        "{0} may contain only letters, numbers, spaces and . ' -";

    [Required(ErrorMessage = "Departure Country is required.")]
    [StringLength(50)]
    [RegularExpression(TextPattern, ErrorMessage = TextMessage)]
    public string DepartureCountry { get; set; } = string.Empty;

    [Required(ErrorMessage = "Destination Country is required.")]
    [StringLength(50)]
    [RegularExpression(TextPattern, ErrorMessage = TextMessage)]
    public string DestinationCountry { get; set; } = string.Empty;

    [Required]
    [FutureDate(ErrorMessage = "Departure Date must be today or in the future.")]
    public DateTime DepartureDate { get; set; }

    [Required(ErrorMessage = "Departure Airport is required.")]
    [StringLength(50)]
    [RegularExpression(TextPattern, ErrorMessage = TextMessage)]
    public string DepartureAirport { get; set; } = string.Empty;

    [Required(ErrorMessage = "Arrival Airport is required.")]
    [StringLength(50)]
    [RegularExpression(TextPattern, ErrorMessage = TextMessage)]
    public string ArrivalAirport { get; set; } = string.Empty;

    [Range(typeof(decimal), "1", "1000000",
        ErrorMessage = "Base Price must be between 1 and 1000000.")]
    public decimal BasePrice { get; set; }

    public decimal GetPrice(FlightClass flightClass)
    {
        return flightClass switch
        {
            FlightClass.Economy => BasePrice,
            FlightClass.Business => BasePrice * 2,
            FlightClass.FirstClass => BasePrice * 3,
            _ => throw new ArgumentException("Invalid flight class.")
        };
    }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DepartureAirport.Equals(ArrivalAirport, StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "Departure Airport and Arrival Airport must be different.");
        }
    }

}