using System.Net;
using System.Text.Json;
using Hms.Api.Data;
using Hms.Api.Endpoints;

namespace Hms.Api.Tests;

public sealed class PatientTests(HmsFactory app) : IClassFixture<HmsFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/api/patient/me")]
    [InlineData("/api/patient/visits")]
    [InlineData("/api/patient/visits/1")]
    public async Task Patient_records_need_a_sign_in(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.CreateClient().GetAsync(url, Ct)).StatusCode);
    }

    [Fact]
    public async Task A_forged_token_is_refused()
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "CfDJ8-not-a-real-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/patient/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Patient_sees_their_own_profile()
    {
        var me = await (await app.PatientAsync()).GetJsonAsync<PatientProfile>("/api/patient/me");
        Assert.Equal(DemoData.PatientAsha, me.Id);
        Assert.Equal("Asha Verma", me.Name);
        Assert.Equal("F", me.Gender);
    }

    [Fact]
    public async Task Visits_are_newest_first_with_their_billed_total()
    {
        var visits = await (await app.PatientAsync()).GetJsonAsync<List<VisitSummary>>("/api/patient/visits");
        Assert.Equal([2, 1], visits.Select(v => v.Number));
        Assert.Null(visits[0].DischargedAt);
        Assert.Equal(0m, visits[0].Billed);
        Assert.Equal(7740m, visits[1].Billed);
    }

    [Fact]
    public async Task Times_are_sent_as_utc()
    {
        var raw = await (await app.PatientAsync()).GetJsonAsync<JsonElement>("/api/patient/visits");
        Assert.EndsWith("Z", raw[0].GetProperty("admittedAt").GetString());
    }

    [Fact]
    public async Task Visit_detail_has_bills_labs_treatment_and_medicines()
    {
        var v = await (await app.PatientAsync()).GetJsonAsync<VisitDetail>("/api/patient/visits/1");
        Assert.Equal(204, v.Room);
        Assert.Equal("Rohan Joshi", v.AdmittedBy);
        var bill = Assert.Single(v.Bills);
        Assert.Equal(7740m, bill.Total);
        Assert.Equal(11.2m, Assert.Single(v.LabReports).Wbc);
        Assert.Equal("Dr. Arjun Mehta", Assert.Single(v.Treatments).Doctor);
        Assert.Equal(2, v.Medicines.Count);
    }

    [Fact]
    public async Task One_patient_cannot_reach_another_patients_visits()
    {
        var ravi = await app.PatientAsync(DemoData.PatientRavi, DemoData.RaviCode);
        var visits = await ravi.GetJsonAsync<List<VisitSummary>>("/api/patient/visits");
        Assert.Equal(77500m, Assert.Single(visits).Billed);

        // Asha has a second visit; Ravi asking for "visit 2" finds nothing rather than hers.
        Assert.Equal(HttpStatusCode.NotFound, (await ravi.GetAsync("/api/patient/visits/2", Ct)).StatusCode);

        // The old API took the patient number in the address. Nothing like that exists now.
        Assert.Equal(HttpStatusCode.NotFound, (await ravi.GetAsync($"/api/patient/{DemoData.PatientAsha}/visits", Ct)).StatusCode);
        var withQuery = await ravi.GetJsonAsync<List<VisitSummary>>($"/api/patient/visits?patientId={DemoData.PatientAsha}");
        Assert.Equal(77500m, Assert.Single(withQuery).Billed);
    }

    [Fact]
    public async Task A_patient_token_opens_no_staff_endpoints()
    {
        var asha = await app.PatientAsync();
        foreach (var url in new[] { "/api/staff/me", "/api/staff/places", "/api/staff/employees", $"/api/staff/patients/{DemoData.PatientAsha}" })
            Assert.Equal(HttpStatusCode.Forbidden, (await asha.GetAsync(url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await asha.PostAsync($"/api/staff/patients/{DemoData.PatientAsha}/access-code", null, Ct)).StatusCode);
    }
}
