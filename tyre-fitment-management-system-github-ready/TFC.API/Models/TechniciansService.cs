using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class TechniciansService
{
    public int Tsid { get; set; }

    public int? TechnicianId { get; set; }

    public int? TfcServiceId { get; set; }

    public virtual ICollection<Task> Tasks { get; set; } = new List<Task>();

    public virtual Technician? Technician { get; set; }

    public virtual TyreFitmentCentresService? TfcService { get; set; }
}
