using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class TyreFitmentCentresService
{
    public int TfcsId { get; set; }

    public int? TfcId { get; set; }

    public int? ServiceId { get; set; }

    public decimal? ServicePrice { get; set; }

    public virtual Service? Service { get; set; }

    public virtual ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();

    public virtual ICollection<TechniciansService> TechniciansServices { get; set; } = new List<TechniciansService>();

    public virtual TyreFitmentCentre? Tfc { get; set; }
}
