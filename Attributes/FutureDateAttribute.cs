using System;
using System.ComponentModel.DataAnnotations;

namespace AirportBooking.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public class FutureDateAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        return value is DateTime date && date.Date >= DateTime.Today;
    }
}