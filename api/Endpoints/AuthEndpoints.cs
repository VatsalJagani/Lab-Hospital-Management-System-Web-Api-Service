using System.Security.Claims;
using Hms.Api.Data;
using Hms.Api.Security;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hms.Api.Endpoints;

public sealed record StaffSignIn(string? UserName, string? Password);
public sealed record PatientSignIn(int? PatientId, string? AccessCode);

public static class AuthEndpoints
{
    public const string RateLimitPolicy = "sign-in";

    // Checked when the user name doesn't exist, so a wrong name takes as long as a wrong password.
    private static readonly string DummyHash = new PasswordHasher<object>().HashPassword(new object(), "not-a-real-password");

    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").RequireRateLimiting(RateLimitPolicy).WithTags("Sign in");
        auth.MapPost("/staff", StaffAsync).WithSummary("Staff sign in with user name and password");
        auth.MapPost("/patient", PatientAsync).WithSummary("Patient sign in with patient number and the access code from their admission slip");
    }

    private static async Task<Results<SignInHttpResult, ProblemHttpResult>> StaffAsync(
        StaffSignIn body, HmsDb db, IPasswordHasher<Employee> hasher, SignInGuard guard)
    {
        var userName = body.UserName?.Trim() ?? "";
        var key = "staff:" + userName;
        if (guard.IsLocked(key)) return Locked();

        var employee = userName.Length == 0 ? null : await db.Employees.SingleOrDefaultAsync(e => e.UserName == userName);
        var result = employee is { Active: true } && !string.IsNullOrEmpty(body.Password)
            ? hasher.VerifyHashedPassword(employee, employee.PasswordHash, body.Password)
            : PasswordVerificationResult.Failed;
        if (employee is null) new PasswordHasher<object>().VerifyHashedPassword(new object(), DummyHash, body.Password ?? "");

        if (result == PasswordVerificationResult.Failed)
        {
            guard.Failed(key);
            return TypedResults.Problem(title: "That user name and password don't match.", statusCode: StatusCodes.Status401Unauthorized);
        }

        guard.Succeeded(key);
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            employee!.PasswordHash = hasher.HashPassword(employee, body.Password!);
            await db.SaveChangesAsync();
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(HmsClaims.Kind, HmsClaims.Staff),
            new Claim(ClaimTypes.NameIdentifier, employee!.Id.ToString()),
            new Claim(ClaimTypes.Name, employee.Name),
            new Claim(ClaimTypes.Role, employee.Role.ToString()),
        ], BearerTokenDefaults.AuthenticationScheme);
        return TypedResults.SignIn(new ClaimsPrincipal(identity), authenticationScheme: BearerTokenDefaults.AuthenticationScheme);
    }

    private static async Task<Results<SignInHttpResult, ProblemHttpResult>> PatientAsync(
        PatientSignIn body, HmsDb db, IPasswordHasher<Patient> hasher, SignInGuard guard)
    {
        var key = "patient:" + body.PatientId;
        if (guard.IsLocked(key)) return Locked();

        var code = AccessCodes.Normalize(body.AccessCode);
        var patient = body.PatientId is int id ? await db.Patients.FindAsync(id) : null;
        var ok = patient is not null && patient.AccessCodeHash.Length > 0 && code.Length > 0
            && hasher.VerifyHashedPassword(patient, patient.AccessCodeHash, code) != PasswordVerificationResult.Failed;
        if (patient is null) new PasswordHasher<object>().VerifyHashedPassword(new object(), DummyHash, code);

        if (!ok)
        {
            guard.Failed(key);
            return TypedResults.Problem(title: "That patient number and access code don't match.", statusCode: StatusCodes.Status401Unauthorized);
        }

        guard.Succeeded(key);
        var identity = new ClaimsIdentity(
        [
            new Claim(HmsClaims.Kind, HmsClaims.Patient),
            new Claim(ClaimTypes.NameIdentifier, patient!.Id.ToString()),
            new Claim(ClaimTypes.Name, patient.Name),
        ], BearerTokenDefaults.AuthenticationScheme);
        return TypedResults.SignIn(new ClaimsPrincipal(identity), authenticationScheme: BearerTokenDefaults.AuthenticationScheme);
    }

    private static ProblemHttpResult Locked() =>
        TypedResults.Problem(
            title: "Too many wrong attempts. Try again in 15 minutes.",
            statusCode: StatusCodes.Status429TooManyRequests);

    public static int UserId(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
