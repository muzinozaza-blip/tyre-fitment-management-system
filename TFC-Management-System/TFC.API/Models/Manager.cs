using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Manager
{
    public int ManagerId { get; set; }

    public int? PersonId { get; set; }

    public int? TfcId { get; set; }

    public virtual Person? Person { get; set; }

    public virtual TyreFitmentCentre? Tfc { get; set; }
}
