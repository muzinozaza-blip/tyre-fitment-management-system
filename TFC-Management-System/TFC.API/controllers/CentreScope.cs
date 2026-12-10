using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TFC.API.Models;

namespace TFC.API.controllers;

/// <summary>
/// Works out which tyre fitment centre the logged-in staff member belongs to
/// (ITAdmins / Managers / Technicians each carry a TFC_ID) and limits queries to it.
/// - Admin, Manager and Staff only see their own centre's data.
/// - An Admin with NO centre assigned is treated as a system-wide admin and sees everything.
/// - A Manager or Staff member with no centre assigned sees nothing (fail closed).
/// </summary>
public sealed class CentreScope
{
    public string? Role { get; private init; }
    public int? TfcId { get; private init; }
    public bool SeesAll { get; private init; }

    public bool Allows(int? tfcId) => SeesAll || (TfcId.HasValue && tfcId.HasValue && tfcId.Value == TfcId.Value);

    public static async Task<CentreScope> ForAsync(TfcDbContext db, ClaimsPrincipal user)
    {
        var role = user.FindFirstValue(ClaimTypes.Role);
        int? tfc = null;
        if (int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var pid))
        {
            tfc = role switch
            {
                "Admin" => await db.Itadmins.Where(x => x.PersonId == pid).Select(x => x.TfcId).FirstOrDefaultAsync(),
                "Manager" => await db.Managers.Where(x => x.PersonId == pid).Select(x => x.TfcId).FirstOrDefaultAsync(),
                "Staff" => await db.Technicians.Where(x => x.PersonId == pid).Select(x => x.TfcId).FirstOrDefaultAsync(),
                _ => null
            };
        }
        return new CentreScope { Role = role, TfcId = tfc, SeesAll = false };
    }

    // ---- query filters ----
    public IQueryable<ServiceRequest> Only(IQueryable<ServiceRequest> q)
    {
        if (SeesAll) return q;
        var t = TfcId;
        return t.HasValue ? q.Where(x => x.TfcService != null && x.TfcService.TfcId == t) : q.Where(x => false);
    }

    public IQueryable<Technician> Only(IQueryable<Technician> q)
    {
        if (SeesAll) return q;
        var t = TfcId;
        return t.HasValue ? q.Where(x => x.TfcId == t) : q.Where(x => false);
    }

    public IQueryable<Manager> Only(IQueryable<Manager> q)
    {
        if (SeesAll) return q;
        var t = TfcId;
        return t.HasValue ? q.Where(x => x.TfcId == t) : q.Where(x => false);
    }

    public IQueryable<TyreFitmentCentresTyre> Only(IQueryable<TyreFitmentCentresTyre> q)
    {
        if (SeesAll) return q;
        var t = TfcId;
        return t.HasValue ? q.Where(x => x.TfcId == t) : q.Where(x => false);
    }

    public IQueryable<TyreFitmentCentresService> Only(IQueryable<TyreFitmentCentresService> q)
    {
        if (SeesAll) return q;
        var t = TfcId;
        return t.HasValue ? q.Where(x => x.TfcId == t) : q.Where(x => false);
    }

    public IQueryable<TyreFitmentCentre> Only(IQueryable<TyreFitmentCentre> q)
    {
        if (SeesAll) return q;
        var t = TfcId;
        return t.HasValue ? q.Where(x => x.TfcId == t) : q.Where(x => false);
    }

    /// <summary>Payment proofs whose service request belongs to this centre.</summary>
    public IQueryable<PaymentProof> OnlyProofs(TfcDbContext db)
    {
        if (SeesAll) return db.PaymentProofs;
        var t = TfcId;
        if (!t.HasValue) return db.PaymentProofs.Where(p => false);
        return db.PaymentProofs.Where(p => db.ServiceRequests.Any(r =>
            r.RequestId == p.RequestId && r.TfcService != null && r.TfcService.TfcId == t));
    }

    /// <summary>
    /// Customers belonging to this centre: linked in Customers_TyreFitmentCentres, or having a request here.
    /// Returns null when the user may see every customer.
    /// </summary>
    public async Task<List<int>?> CustomerIdsAsync(TfcDbContext db)
    {
        if (SeesAll) return null;
        var t = TfcId;
        if (!t.HasValue) return new List<int>();

        var linked = await db.CustomersTyreFitmentCentres.Where(x => x.TfcId == t).Select(x => x.CustomerId).ToListAsync();
        var notes = await db.ServiceRequests
            .Where(x => x.TfcService != null && x.TfcService.TfcId == t && x.Note != null)
            .Select(x => x.Note).ToListAsync();

        return linked.Where(i => i.HasValue).Select(i => i!.Value)
            .Concat(notes.Select(RequestNoteHelper.ParseCustomerId).Where(i => i.HasValue).Select(i => i!.Value))
            .Distinct().ToList();
    }
}
