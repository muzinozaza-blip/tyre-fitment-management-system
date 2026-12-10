using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class TyreSize
{
    public int Tsid { get; set; }

    public string? TyreSizeDesc { get; set; }

    public virtual ICollection<Tyre> Tyres { get; set; } = new List<Tyre>();
}
