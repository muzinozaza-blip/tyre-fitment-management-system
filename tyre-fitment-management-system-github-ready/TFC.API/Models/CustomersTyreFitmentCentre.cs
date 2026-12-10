using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class CustomersTyreFitmentCentre
{
    public int Ctid { get; set; }

    public int? CustomerId { get; set; }

    public int? TfcId { get; set; }

    public string? LoyaltyNo { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual TyreFitmentCentre? Tfc { get; set; }
}
