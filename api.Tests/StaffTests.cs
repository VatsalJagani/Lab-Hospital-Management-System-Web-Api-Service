using System.Net;
using System.Net.Http.Json;
using Hms.Api.Data;
using Hms.Api.Endpoints;

namespace Hms.Api.Tests;

public sealed class StaffTests(HmsFactory app) : IClassFixture<HmsFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Staff_see_the_shift_schedule_and_the_staff_list()
    {
        var nurse = await app.StaffAsync("mpatel");
        Assert.Equal(new StaffProfile(4, "Meera Patel", StaffRole.Nurse), await nurse.GetJsonAsync<StaffProfile>("/api/staff/me"));

        var places = await nurse.GetJsonAsync<List<PlaceSchedule>>("/api/staff/places");
        var icu = places.Single(p => p.Name == "ICU");
        Assert.Equal("Dr. Arjun Mehta", icu.Shift1?.Name);
        Assert.Null(icu.Shift3);

        var staff = await nurse.GetJsonAsync<List<StaffMember>>("/api/staff/employees");
        Assert.Equal(7, staff.Count);
    }

    [Fact]
    public async Task Staff_records_need_a_sign_in()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.CreateClient().GetAsync("/api/staff/places", Ct)).StatusCode);
    }

    [Fact]
    public async Task Only_admins_change_shifts()
    {
        foreach (var user in new[] { "mpatel", "drmehta", "rjoshi" })
        {
            var client = await app.StaffAsync(user);
            var res = await client.PutAsJsonAsync("/api/staff/places/1/shifts/1", new { employeeId = 5 }, Ct);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        }
    }

    [Fact]
    public async Task Admin_puts_someone_on_a_shift_and_clears_it()
    {
        using var fresh = new HmsFactory();
        var admin = await fresh.StaffAsync("admin");

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/staff/places/2/shifts/3", new { employeeId = 4 }, Ct)).StatusCode);
        var icu = (await admin.GetJsonAsync<List<PlaceSchedule>>("/api/staff/places")).Single(p => p.Id == 2);
        Assert.Equal(new OnShift(4, "Meera Patel"), icu.Shift3);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/staff/places/2/shifts/3", new { employeeId = (int?)null }, Ct)).StatusCode);
        icu = (await admin.GetJsonAsync<List<PlaceSchedule>>("/api/staff/places")).Single(p => p.Id == 2);
        Assert.Null(icu.Shift3);
    }

    [Theory]
    [InlineData("/api/staff/places/1/shifts/4", 4, HttpStatusCode.BadRequest)]
    [InlineData("/api/staff/places/1/shifts/0", 4, HttpStatusCode.BadRequest)]
    [InlineData("/api/staff/places/1/shifts/1", 99, HttpStatusCode.BadRequest)]
    [InlineData("/api/staff/places/99/shifts/1", 4, HttpStatusCode.NotFound)]
    public async Task Shift_changes_are_checked(string url, int employeeId, HttpStatusCode expected)
    {
        var admin = await app.StaffAsync("admin");
        Assert.Equal(expected, (await admin.PutAsJsonAsync(url, new { employeeId }, Ct)).StatusCode);
    }

    [Fact]
    public async Task Someone_who_has_left_cannot_be_put_on_a_shift()
    {
        using var fresh = new HmsFactory();
        fresh.WithDb(db => { db.Employees.Single(e => e.Id == 5).Active = false; return db.SaveChanges(); });
        var admin = await fresh.StaffAsync("admin");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/staff/places/1/shifts/1", new { employeeId = 5 }, Ct)).StatusCode);
        Assert.DoesNotContain(await admin.GetJsonAsync<List<StaffMember>>("/api/staff/employees"), e => e.Id == 5);
    }

    [Fact]
    public async Task Reception_issues_a_new_code_and_the_old_one_stops_working()
    {
        using var fresh = new HmsFactory();
        var reception = await fresh.StaffAsync("rjoshi");

        var card = await reception.GetJsonAsync<PatientCard>($"/api/staff/patients/{DemoData.PatientRavi}");
        Assert.Equal("Ravi Shah", card.Name);
        Assert.True(card.HasAccessCode);

        var res = await reception.PostAsync($"/api/staff/patients/{DemoData.PatientRavi}/access-code", null, Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var issued = (await res.Content.ReadFromJsonAsync<NewAccessCode>(Json.Options, Ct))!;
        Assert.Matches("^[A-HJKMNP-Z2-9]{4}-[A-HJKMNP-Z2-9]{4}$", issued.AccessCode);

        var signIn = fresh.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await signIn.PostAsJsonAsync("/api/auth/patient", new { patientId = DemoData.PatientRavi, accessCode = DemoData.RaviCode }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await signIn.PostAsJsonAsync("/api/auth/patient", new { patientId = DemoData.PatientRavi, accessCode = issued.AccessCode.ToLowerInvariant() }, Ct)).StatusCode);

        Assert.DoesNotContain(issued.AccessCode, fresh.WithDb(db => db.Patients.Single(p => p.Id == DemoData.PatientRavi).AccessCodeHash));
    }

    [Fact]
    public async Task A_new_code_lifts_a_lock()
    {
        using var fresh = new HmsFactory();
        var signIn = fresh.CreateClient();
        for (var i = 0; i < 5; i++)
            await signIn.PostAsJsonAsync("/api/auth/patient", new { patientId = DemoData.PatientAsha, accessCode = "NOPE-NOPE" }, Ct);

        var admin = await fresh.StaffAsync("admin");
        var issued = (await (await admin.PostAsync($"/api/staff/patients/{DemoData.PatientAsha}/access-code", null, Ct))
            .Content.ReadFromJsonAsync<NewAccessCode>(Json.Options, Ct))!;
        Assert.Equal(HttpStatusCode.OK,
            (await signIn.PostAsJsonAsync("/api/auth/patient", new { patientId = DemoData.PatientAsha, accessCode = issued.AccessCode }, Ct)).StatusCode);
    }

    [Fact]
    public async Task Doctors_nurses_and_lab_staff_cannot_issue_codes()
    {
        foreach (var user in new[] { "drmehta", "mpatel", "squreshi" })
        {
            var client = await app.StaffAsync(user);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync($"/api/staff/patients/{DemoData.PatientAsha}/access-code", null, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/staff/patients/{DemoData.PatientAsha}", Ct)).StatusCode);
        }
    }

    [Fact]
    public async Task Issuing_a_code_for_an_unknown_patient_is_not_found()
    {
        var admin = await app.StaffAsync("admin");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/api/staff/patients/999999/access-code", null, Ct)).StatusCode);
    }

    [Fact]
    public async Task A_staff_token_reads_no_patient_endpoints()
    {
        var admin = await app.StaffAsync("admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/patient/visits", Ct)).StatusCode);
    }
}
