using System.Net;
using System.Net.Http.Json;
using Hms.Api.Data;

namespace Hms.Api.Tests;

public sealed class SignInTests(HmsFactory app) : IClassFixture<HmsFactory>, IDisposable
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => app.ForgetFailedSignIns();

    private Task<HttpResponseMessage> Patient(object body) => app.CreateClient().PostAsJsonAsync("/api/auth/patient", body, Ct);
    private Task<HttpResponseMessage> Staff(object body) => app.CreateClient().PostAsJsonAsync("/api/auth/staff", body, Ct);

    [Theory]
    [InlineData("DEMO-2027")]
    [InlineData("demo2027")]
    [InlineData(" demo - 2027 ")]
    public async Task Patient_signs_in_with_the_code_however_it_is_typed(string code)
    {
        var res = await Patient(new { patientId = DemoData.PatientAsha, accessCode = code });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var token = await res.Content.ReadFromJsonAsync<HmsFactory.Token>(Ct);
        Assert.False(string.IsNullOrEmpty(token!.AccessToken));
        Assert.Equal(3600, token.ExpiresIn);
    }

    [Fact]
    public async Task A_wrong_code_and_an_unknown_patient_get_the_same_answer()
    {
        var wrongCode = await Patient(new { patientId = DemoData.PatientAsha, accessCode = DemoData.RaviCode });
        var unknown = await Patient(new { patientId = 999_999, accessCode = DemoData.AshaCode });
        var empty = await Patient(new { });

        foreach (var res in new[] { wrongCode, unknown, empty })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
            Assert.Equal("That patient number and access code don't match.", (await res.ProblemAsync()).GetProperty("title").GetString());
        }
    }

    [Fact]
    public async Task Five_wrong_codes_lock_the_patient_number_even_against_the_right_code()
    {
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await Patient(new { patientId = DemoData.PatientRavi, accessCode = $"WRONG-00{i}" })).StatusCode);

        var right = await Patient(new { patientId = DemoData.PatientRavi, accessCode = DemoData.RaviCode });
        Assert.Equal(HttpStatusCode.TooManyRequests, right.StatusCode);
        Assert.Contains("15 minutes", (await right.ProblemAsync()).GetProperty("title").GetString());

        // Other patients are not affected.
        Assert.Equal(HttpStatusCode.OK, (await Patient(new { patientId = DemoData.PatientAsha, accessCode = DemoData.AshaCode })).StatusCode);
    }

    [Fact]
    public async Task Unknown_patient_numbers_lock_too_so_a_lock_says_nothing_about_who_exists()
    {
        for (var i = 0; i < 5; i++) await Patient(new { patientId = 424242, accessCode = "AAAA-AAAA" });
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Patient(new { patientId = 424242, accessCode = "AAAA-AAAA" })).StatusCode);
    }

    [Fact]
    public async Task Staff_sign_in_checks_the_password()
    {
        Assert.Equal(HttpStatusCode.OK, (await Staff(new { userName = "drmehta", password = DemoData.StaffPassword })).StatusCode);

        var wrong = await Staff(new { userName = "drmehta", password = "demo-hms-2026" });
        var unknown = await Staff(new { userName = "nobody", password = DemoData.StaffPassword });
        foreach (var res in new[] { wrong, unknown })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
            Assert.Equal("That user name and password don't match.", (await res.ProblemAsync()).GetProperty("title").GetString());
        }
    }

    [Fact]
    public async Task Staff_lock_after_five_wrong_passwords()
    {
        for (var i = 0; i < 5; i++) await Staff(new { userName = "ikhan", password = "guess" + i });
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Staff(new { userName = "ikhan", password = DemoData.StaffPassword })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Staff(new { userName = "IKHAN", password = DemoData.StaffPassword })).StatusCode);
    }

    [Fact]
    public async Task A_staff_member_who_has_left_cannot_sign_in()
    {
        using var fresh = new HmsFactory();
        fresh.WithDb(db => { db.Employees.Single(e => e.UserName == "squreshi").Active = false; return db.SaveChanges(); });
        var res = await fresh.CreateClient().PostAsJsonAsync("/api/auth/staff", new { userName = "squreshi", password = DemoData.StaffPassword }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Passwords_and_codes_are_stored_only_as_hashes()
    {
        var (staffHashes, codeHashes) = app.WithDb(db => (
            db.Employees.Select(e => e.PasswordHash).ToList(),
            db.Patients.Select(p => p.AccessCodeHash).ToList()));
        Assert.All(staffHashes, h => { Assert.DoesNotContain(DemoData.StaffPassword, h); Assert.True(h.Length > 40); });
        Assert.All(codeHashes, h => { Assert.DoesNotContain("DEMO", h); Assert.True(h.Length > 40); });
    }

    [Fact]
    public async Task Sign_ins_are_rate_limited_per_address()
    {
        using var strict = new StrictRateFactory();
        var client = strict.CreateClient();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            codes.Add((await client.PostAsJsonAsync("/api/auth/staff", new { userName = $"user{i}", password = "x" }, Ct)).StatusCode);
        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], codes);
    }

    [Fact]
    public async Task A_forwarded_address_is_ignored_unless_it_comes_from_a_trusted_proxy()
    {
        // Untrusted: a caller can't dodge the limit by making up X-Forwarded-For values.
        using var strict = new StrictRateFactory();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            codes.Add((await SignInFrom(strict, $"203.0.113.{i}")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, codes[^1]);

        // Trusted (the web client): each visitor has their own allowance.
        using var behind = new StrictRateBehindClientFactory();
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.Unauthorized, (await SignInFrom(behind, "203.0.113.7")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SignInFrom(behind, "203.0.113.7")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInFrom(behind, "203.0.113.8")).StatusCode);
    }

    private async Task<HttpResponseMessage> SignInFrom(HmsFactory factory, string address)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/staff")
        {
            Content = JsonContent.Create(new { userName = "nobody", password = "x" }),
        };
        request.Headers.Add("X-Forwarded-For", address);
        return await factory.CreateClient().SendAsync(request, Ct);
    }
}
