using System.Net;
using Hms.Api.Data;
using Hms.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace Hms.Api.Tests;

public sealed class HostTests(HmsFactory app) : IClassFixture<HmsFactory>
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Health_reports_healthy_with_the_database_reachable()
    {
        var res = await app.CreateClient().GetAsync("/health", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Healthy", await res.Content.ReadAsStringAsync(Ct));
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/api/patient/me")]
    [InlineData("/no-such-page")]
    public async Task Every_answer_carries_the_security_headers(string url)
    {
        var res = await app.CreateClient().GetAsync(url, Ct);
        Assert.Equal("nosniff", res.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", res.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", res.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("default-src 'none'", res.Headers.GetValues("Content-Security-Policy").Single());
        Assert.True(res.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Errors_come_back_as_problem_details()
    {
        var res = await app.CreateClient().GetAsync("/no-such-page", Ct);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task The_api_description_is_only_served_in_development()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await app.CreateClient().GetAsync("/openapi/v1.json", Ct)).StatusCode);

        using var dev = new DevelopmentFactory();
        var res = await dev.CreateClient().GetAsync("/openapi/v1.json", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var doc = await res.Content.ReadAsStringAsync(Ct);
        Assert.Contains("/api/auth/patient", doc);
        Assert.Contains("/api/staff/places/{id}/shifts/{shift}", doc);
    }

    [Fact]
    public void The_database_matches_the_migrations()
    {
        app.WithDb(db =>
        {
            Assert.Empty(db.Database.GetPendingMigrations());
            Assert.False(db.Database.HasPendingModelChanges());
            return 0;
        });
    }

    [Fact]
    public void Demo_data_is_only_loaded_once()
    {
        var before = app.WithDb(db => db.Visits.Count());
        app.WithDb(db =>
        {
            DemoData.Seed(db, new Microsoft.AspNetCore.Identity.PasswordHasher<Employee>(), new Microsoft.AspNetCore.Identity.PasswordHasher<Patient>(), DateOnly.FromDateTime(DateTime.UtcNow));
            return 0;
        });
        Assert.Equal(before, app.WithDb(db => db.Visits.Count()));
    }
}

public sealed class AccessCodeTests
{
    [Fact]
    public void Codes_avoid_characters_that_are_easy_to_misread()
    {
        var codes = Enumerable.Range(0, 2000).Select(_ => AccessCodes.Generate()).ToList();
        Assert.All(codes, c => Assert.Matches("^[A-HJKMNP-Z2-9]{4}-[A-HJKMNP-Z2-9]{4}$", c));
        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.DoesNotContain(codes, c => c.IndexOfAny(['0', 'O', '1', 'I', 'L']) >= 0);
    }

    [Theory]
    [InlineData("abcd-efgh", "ABCD-EFGH")]
    [InlineData("ABCDEFGH", "ABCD-EFGH")]
    [InlineData(" ab cd ef gh ", "ABCD-EFGH")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData("abc", "ABC")]
    public void Codes_are_normalized(string? typed, string expected) => Assert.Equal(expected, AccessCodes.Normalize(typed));
}

public sealed class SignInGuardTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public void Locks_after_five_failures_and_unlocks_after_fifteen_minutes()
    {
        var clock = new Clock();
        var guard = new SignInGuard(clock);
        for (var i = 0; i < 4; i++) guard.Failed("k");
        Assert.False(guard.IsLocked("k"));
        guard.Failed("k");
        Assert.True(guard.IsLocked("k"));

        clock.Now += TimeSpan.FromMinutes(14);
        Assert.True(guard.IsLocked("k"));
        clock.Now += TimeSpan.FromMinutes(2);
        Assert.False(guard.IsLocked("k"));

        // A fresh run of five is needed after the lock ends.
        guard.Failed("k");
        Assert.False(guard.IsLocked("k"));
    }

    [Fact]
    public void A_success_resets_the_count()
    {
        var guard = new SignInGuard(new Clock());
        for (var i = 0; i < 4; i++) guard.Failed("k");
        guard.Succeeded("k");
        for (var i = 0; i < 4; i++) guard.Failed("k");
        Assert.False(guard.IsLocked("k"));
    }

    [Fact]
    public void Memory_stays_bounded_but_locks_survive()
    {
        var guard = new SignInGuard(new Clock());
        for (var i = 0; i < SignInGuard.MaxFailures; i++) guard.Failed("locked");
        for (var i = 0; i < SignInGuard.MaxRemembered + 50; i++) guard.Failed("made-up-" + i);
        Assert.True(guard.Remembered <= SignInGuard.MaxRemembered);
        Assert.True(guard.IsLocked("locked"));
    }
}
