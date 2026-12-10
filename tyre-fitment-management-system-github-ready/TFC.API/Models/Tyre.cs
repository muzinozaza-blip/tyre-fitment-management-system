using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Tyre
{
    public int TyreId { get; set; }

    public int? TyreTypeId { get; set; }

    public int? TyreBrandId { get; set; }

    public int? TyreSizeId { get; set; }

    public int? CustomerId { get; set; }

    public string? CustomBrand { get; set; }

    public string? Status { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();

    public virtual TyreBrand? TyreBrand { get; set; }

    public virtual ICollection<TyreFitmentCentresTyre> TyreFitmentCentresTyres { get; set; } = new List<TyreFitmentCentresTyre>();

    public virtual TyreSize? TyreSize { get; set; }

    public virtual TyreType? TyreType { get; set; }
}
