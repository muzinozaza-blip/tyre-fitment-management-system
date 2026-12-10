using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Technician
{
    public int TechnicianId { get; set; }

    public int? PersonId { get; set; }

    public int? TfcId { get; set; }

    public virtual Person? Person { get; set; }

    public virtual ICollection<TechniciansService> TechniciansServices { get; set; } = new List<TechniciansService>();

    public virtual TyreFitmentCentre? Tfc { get; set; }
}
