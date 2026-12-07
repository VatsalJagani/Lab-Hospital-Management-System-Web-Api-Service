using System.Security.Claims;
using Hms.Api.Data;
using Hms.Api.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Hms.Api.Endpoints;

public sealed record PatientProfile(int Id, string Name, string Gender, DateOnly? BirthDate, string? City, DateOnly RegisteredOn);
public sealed record VisitSummary(int Number, int? Room, DateTime AdmittedAt, DateTime? DischargedAt, decimal Billed, int LabReports);
public sealed record BillLine(DateOnly Date, decimal DoctorFee, decimal RoomFee, decimal LabFee, decimal MedicineFee, decimal OperationFee, decimal OtherFee, decimal Total);
public sealed record LabLine(DateOnly Date, decimal? Glucose, decimal? Hemoglobin, decimal? Rbc, decimal? Wbc, decimal? Afp, decimal? Hcg, decimal? Psa, string? Notes, decimal Cost);
public sealed record TreatmentLine(DateOnly Date, string Doctor, string? Medicines, string? LabTests, string? Advice);
public sealed record MedicineLine(DateOnly Date, string Description, decimal Cost);
public sealed record VisitDetail(
    int Number, int? Room, DateTime AdmittedAt, DateTime? DischargedAt, string AdmittedBy, decimal Billed,
    IReadOnlyList<BillLine> Bills, IReadOnlyList<LabLine> LabReports, IReadOnlyList<TreatmentLine> Treatments, IReadOnlyList<MedicineLine> Medicines);

/// <summary>
/// A signed-in patient sees only their own records. The patient number always comes from the
/// sign-in token, never from the address, so one patient can't read another's.
/// </summary>
public static class PatientEndpoints
{
    public static void MapPatient(this IEndpointRouteBuilder app)
    {
        var me = app.MapGroup("/api/patient").RequireAuthorization(Policies.Patient).WithTags("Patient");
        me.MapGet("/me", ProfileAsync).WithSummary("The signed-in patient's details");
        me.MapGet("/visits", VisitsAsync).WithSummary("The signed-in patient's stays, newest first");
        me.MapGet("/visits/{number:int}", VisitAsync).WithSummary("Bills, lab reports, treatment and medicines for one stay");
    }

    private static async Task<Results<Ok<PatientProfile>, NotFound>> ProfileAsync(ClaimsPrincipal user, HmsDb db)
    {
        var p = await db.Patients.FindAsync(user.UserId());
        return p is null ? TypedResults.NotFound() : TypedResults.Ok(new PatientProfile(p.Id, p.Name, p.Gender, p.BirthDate, p.City, p.RegisteredOn));
    }

    private static async Task<Ok<List<VisitSummary>>> VisitsAsync(ClaimsPrincipal user, HmsDb db)
    {
        var id = user.UserId();
        var visits = await db.Visits.AsNoTracking().AsSplitQuery().Where(v => v.PatientId == id)
            .Include(v => v.Bills).Include(v => v.LabReports).ToListAsync();
        return TypedResults.Ok(visits
            .OrderByDescending(v => v.Number)
            .Select(v => new VisitSummary(v.Number, v.Room, v.AdmittedAt, v.DischargedAt, v.Bills.Sum(b => b.Total), v.LabReports.Count))
            .ToList());
    }

    private static async Task<Results<Ok<VisitDetail>, NotFound>> VisitAsync(int number, ClaimsPrincipal user, HmsDb db)
    {
        var id = user.UserId();
        var v = await db.Visits.AsNoTracking().AsSplitQuery()
            .Include(x => x.AdmittedBy)
            .Include(x => x.Bills).Include(x => x.LabReports).Include(x => x.Medicines)
            .Include(x => x.Treatments).ThenInclude(t => t.Doctor)
            .SingleOrDefaultAsync(x => x.PatientId == id && x.Number == number);
        if (v is null) return TypedResults.NotFound();

        return TypedResults.Ok(new VisitDetail(
            v.Number, v.Room, v.AdmittedAt, v.DischargedAt, v.AdmittedBy?.Name ?? "", v.Bills.Sum(b => b.Total),
            [.. v.Bills.OrderBy(b => b.Date).Select(b => new BillLine(b.Date, b.DoctorFee, b.RoomFee, b.LabFee, b.MedicineFee, b.OperationFee, b.OtherFee, b.Total))],
            [.. v.LabReports.OrderBy(l => l.Date).Select(l => new LabLine(l.Date, l.Glucose, l.Hemoglobin, l.Rbc, l.Wbc, l.Afp, l.Hcg, l.Psa, l.Notes, l.Cost))],
            [.. v.Treatments.OrderBy(t => t.Date).Select(t => new TreatmentLine(t.Date, t.Doctor?.Name ?? "", t.Medicines, t.LabTests, t.Advice))],
            [.. v.Medicines.OrderBy(m => m.Date).Select(m => new MedicineLine(m.Date, m.Description, m.Cost))]));
    }
}
