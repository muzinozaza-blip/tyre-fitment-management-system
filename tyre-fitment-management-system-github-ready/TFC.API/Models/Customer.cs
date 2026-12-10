using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Customer
{
    public int CustomerId { get; set; }

    public int PersonId { get; set; }

    public virtual Person Person { get; set; } = null!;

    public virtual ICollection<CustomersTyreFitmentCentre> CustomersTyreFitmentCentres { get; set; } = new List<CustomersTyreFitmentCentre>();

    public virtual ICollection<Tyre> Tyres { get; set; } = new List<Tyre>();

    public virtual ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
}