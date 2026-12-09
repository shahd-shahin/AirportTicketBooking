using System.Collections.Generic;
using System.Linq;
using AirportBooking.Models;

namespace AirportBooking.Services;

public class PassengerService
{
    private readonly FileService fileService;

    public PassengerService(FileService fileService)
    {
        this.fileService = fileService;
    }

    public List<Passenger> GetAll() => fileService.LoadPassengers();

    public Passenger? GetById(int id) =>
        GetAll().FirstOrDefault(p => p.Id == id);

    public Passenger Register(int id, string name)
    {
        List<Passenger> passengers = GetAll();

        Passenger passenger = new Passenger { Id = id, Name = name };

        passengers.Add(passenger);
        fileService.SavePassengers(passengers);

        return passenger;
    }
}