using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Task
{
    public int TaskId { get; set; }

    public int? RequestId { get; set; }

    public int? TechServiceId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public string? Note { get; set; }

    public virtual ServiceRequest? Request { get; set; }

    public virtual TechniciansService? TechService { get; set; }
}
