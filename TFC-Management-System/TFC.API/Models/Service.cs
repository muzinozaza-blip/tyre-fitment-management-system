using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Service
{
    public int ServiceId { get; set; }

    public string? ServiceName { get; set; }

    public string? ServiceDescription { get; set; }

    public string? ImageUrl { get; set; }

    public virtual ICollection<TyreFitmentCentresService> TyreFitmentCentresServices { get; set; } = new List<TyreFitmentCentresService>();
}
