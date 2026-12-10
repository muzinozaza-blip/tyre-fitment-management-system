using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Vehicle
{
    public int VehicleId { get; set; }

    public int? CustomerId { get; set; }

    public string? RegistrationNumber { get; set; }

    public int? VehicleMakeId { get; set; }

    public string? VehicleModel { get; set; }

    public int? VehicleTypeId { get; set; }

    public string? Year { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual VehicleMake? VehicleMake { get; set; }

    public virtual VehicleType? VehicleType { get; set; }
}
