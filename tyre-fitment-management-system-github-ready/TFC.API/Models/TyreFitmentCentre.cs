using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class TyreFitmentCentre
{
    public int TfcId { get; set; }

    public string? Name { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public int? LocationId { get; set; }

    public string? Street { get; set; }

    public virtual ICollection<CustomersTyreFitmentCentre> CustomersTyreFitmentCentres { get; set; } = new List<CustomersTyreFitmentCentre>();

    public virtual ICollection<Itadmin> Itadmins { get; set; } = new List<Itadmin>();

    public virtual Location? Location { get; set; }

    public virtual ICollection<Manager> Managers { get; set; } = new List<Manager>();

    public virtual ICollection<Technician> Technicians { get; set; } = new List<Technician>();

    public virtual ICollection<TyreFitmentCentresService> TyreFitmentCentresServices { get; set; } = new List<TyreFitmentCentresService>();

    public virtual ICollection<TyreFitmentCentresTyre> TyreFitmentCentresTyres { get; set; } = new List<TyreFitmentCentresTyre>();
}
