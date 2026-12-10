using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class TyreType
{
    public int Ttid { get; set; }

    public string? TyreTypeName { get; set; }

    public virtual ICollection<Tyre> Tyres { get; set; } = new List<Tyre>();

    public virtual ICollection<VehiclesTyresCompatibility> VehiclesTyresCompatibilities { get; set; } = new List<VehiclesTyresCompatibility>();
}
