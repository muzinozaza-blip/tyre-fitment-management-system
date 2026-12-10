using System;
using System.Collections.Generic;

namespace TFC.API.Models;

public partial class Person
{
    public int PersonId { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? Email { get; set; }

    public string? Username { get; set; }

    public string? IdNo { get; set; }

    public int? LocationId { get; set; }

    public string? Street { get; set; }

    public virtual ICollection<Customer> Customers { get; set; } = new List<Customer>();

    public virtual ICollection<Itadmin> Itadmins { get; set; } = new List<Itadmin>();

    public virtual Location? Location { get; set; }

    public virtual ICollection<Manager> Managers { get; set; } = new List<Manager>();

    public virtual ICollection<Technician> Technicians { get; set; } = new List<Technician>();
}
