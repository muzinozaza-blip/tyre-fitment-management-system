using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class VehicleMake
{
    public int Vmid { get; set; }

    public string? VehicleMakeName { get; set; }

    public virtual ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
}
