using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class TyreFitmentCentresTyre
{
    public int Ttid { get; set; }

    public int? TyreId { get; set; }

    public int? TfcId { get; set; }

    public int? StockQuantity { get; set; }

    public decimal? UnitPrice { get; set; }

    public int? TyreStatusId { get; set; }

    public virtual TyreFitmentCentre? Tfc { get; set; }

    public virtual Tyre? Tyre { get; set; }
}
