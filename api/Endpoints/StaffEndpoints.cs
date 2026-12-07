using System.Security.Claims;
using Hms.Api.Data;
using Hms.Api.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hms.Api.Endpoints;

public sealed record StaffProfile(int Id, string Name, StaffRole Role);
public sealed record StaffMember(int Id, string Name, StaffRole Role);
public sealed record OnShift(int Id, string Name);
public sealed record PlaceSchedule(int Id, string Kind, string Name, OnShift? Shift1, OnShift? Shift2, OnShift? Shift3);
public sealed record ShiftChange(int? EmployeeId);
public sealed record PatientCard(int Id, string Name, DateOnly RegisteredOn, bool HasAccessCode);
public sealed record NewAccessCode(int PatientId, string AccessCode);

public static class StaffEndpoints
{
    public static void MapStaff(this IEndpointRouteBuilder app)
    {
        var staff = app.MapGroup("/api/staff").RequireAuthorization(Policies.Staff).WithTags("Staff");
        staff.MapGet("/me", ProfileAsync).WithSummary("The signed-in staff member");
        staff.MapGet("/employees", EmployeesAsync).WithSummary("Active staff, for picking who is on a shift");
        staff.MapGet("/places", PlacesAsync).WithSummary("Who is on each shift at each ward, ICU and theatre");
        staff.MapPut("/places/{id:int}/shifts/{shift:int}", SetShiftAsync)
            .RequireAuthorization(Policies.Admin)
            .WithSummary("Put someone on a shift, or clear it with a null employeeId (admins only)");
        staff.MapGet("/patients/{id:int}", PatientAsync)
            .RequireAuthorization(Policies.IssueAccessCodes)
            .WithSummary("Check a patient's name before issuing a code (admin and reception)");
        staff.MapPost("/patients/{id:int}/access-code", IssueCodeAsync)
            .RequireAuthorization(Policies.IssueAccessCodes)
            .WithSummary("Issue a new access code for a patient's slip. The code is shown once; any old code stops working.");
    }

    private static async Task<Results<Ok<StaffProfile>, NotFound>> ProfileAsync(ClaimsPrincipal user, HmsDb db)
    {
        var e = await db.Employees.FindAsync(user.UserId());
        return e is null ? TypedResults.NotFound() : TypedResults.Ok(new StaffProfile(e.Id, e.Name, e.Role));
    }

    private static async Task<Ok<List<StaffMember>>> EmployeesAsync(HmsDb db) =>
        TypedResults.Ok(await db.Employees.AsNoTracking().Where(e => e.Active).OrderBy(e => e.Name)
            .Select(e => new StaffMember(e.Id, e.Name, e.Role)).ToListAsync());

    private static async Task<Ok<List<PlaceSchedule>>> PlacesAsync(HmsDb db)
    {
        var names = await db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Name);
        OnShift? On(int? id) => id is int i && names.TryGetValue(i, out var n) ? new OnShift(i, n) : null;
        var places = await db.Places.AsNoTracking().OrderBy(p => p.Id).ToListAsync();
        return TypedResults.Ok(places.Select(p => new PlaceSchedule(p.Id, p.Kind, p.Name, On(p.Shift1Id), On(p.Shift2Id), On(p.Shift3Id))).ToList());
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> SetShiftAsync(int id, int shift, ShiftChange body, HmsDb db)
    {
        if (shift is < 1 or > 3)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["shift"] = ["Shift is 1, 2 or 3."] });
        var place = await db.Places.FindAsync(id);
        if (place is null) return TypedResults.NotFound();
        if (body.EmployeeId is int empId && !await db.Employees.AnyAsync(e => e.Id == empId && e.Active))
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["employeeId"] = ["No active staff member has that number."] });

        switch (shift)
        {
            case 1: place.Shift1Id = body.EmployeeId; break;
            case 2: place.Shift2Id = body.EmployeeId; break;
            default: place.Shift3Id = body.EmployeeId; break;
        }
        await db.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<PatientCard>, NotFound>> PatientAsync(int id, HmsDb db)
    {
        var p = await db.Patients.FindAsync(id);
        return p is null ? TypedResults.NotFound() : TypedResults.Ok(new PatientCard(p.Id, p.Name, p.RegisteredOn, p.AccessCodeHash.Length > 0));
    }

    private static async Task<Results<Ok<NewAccessCode>, NotFound>> IssueCodeAsync(
        int id, HmsDb db, IPasswordHasher<Patient> hasher, SignInGuard guard, ILoggerFactory logs, ClaimsPrincipal user)
    {
        var p = await db.Patients.FindAsync(id);
        if (p is null) return TypedResults.NotFound();
        var code = AccessCodes.Generate();
        p.AccessCodeHash = hasher.HashPassword(p, code);
        await db.SaveChangesAsync();
        guard.Succeeded("patient:" + id);
        logs.CreateLogger("Hms.AccessCodes").LogInformation("Staff member {StaffId} issued a new access code for patient {PatientId}", user.UserId(), id);
        return TypedResults.Ok(new NewAccessCode(id, code));
    }
}
