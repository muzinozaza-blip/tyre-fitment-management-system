using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class VehiclesTyresCompatibility
{
    public int CompatibilityId { get; set; }

    public int? VehicleTypeId { get; set; }

    public int? TyreTypeId { get; set; }

    public string? Note { get; set; }

    public virtual TyreType? TyreType { get; set; }

    public virtual VehicleType? VehicleType { get; set; }
}
