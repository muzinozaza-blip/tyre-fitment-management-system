using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class VehicleType
{
    public int Vtid { get; set; }

    public string? VehicleTypeName { get; set; }

    public virtual ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();

    public virtual ICollection<VehiclesTyresCompatibility> VehiclesTyresCompatibilities { get; set; } = new List<VehiclesTyresCompatibility>();
}
