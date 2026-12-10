using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class ServiceRequest
{
    public int RequestId { get; set; }

    public int? TfcServiceId { get; set; }

    public DateTime? RequestDate { get; set; }

    public int? StatusId { get; set; }

    public decimal? TotalPrice { get; set; }

    public string? Note { get; set; }

    public int? TyreId { get; set; }

    public virtual Status? Status { get; set; }

    public virtual ICollection<Task> Tasks { get; set; } = new List<Task>();

    public virtual TyreFitmentCentresService? TfcService { get; set; }

    public virtual Tyre? Tyre { get; set; }
}
