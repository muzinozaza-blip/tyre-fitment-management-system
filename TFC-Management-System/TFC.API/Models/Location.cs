using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Location
{
    public int LocationId { get; set; }

    public int? CityId { get; set; }

    public string? LocationName { get; set; }

    public virtual ICollection<Person> People { get; set; } = new List<Person>();

    public virtual ICollection<TyreFitmentCentre> TyreFitmentCentres { get; set; } = new List<TyreFitmentCentre>();
}
