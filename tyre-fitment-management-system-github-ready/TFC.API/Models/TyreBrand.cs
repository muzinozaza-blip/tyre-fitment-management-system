using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class TyreBrand
{
    public int Tbid { get; set; }

    public string? TyreBrandName { get; set; }

    public virtual ICollection<Tyre> Tyres { get; set; } = new List<Tyre>();
}
