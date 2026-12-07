using System.Net.Http.Headers;
using System.Net.Http.Json;
using Hms.Api.Data;
using Hms.Api.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Hms.Api.Tests;

/// <summary>Runs the real API against its own throwaway SQLite file, with the demo data loaded.</summary>
public class HmsFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"hms-test-{Guid.NewGuid():N}.db");

    protected virtual int SignInsPerMinute => 10_000;
    protected virtual string Environment => "Testing";
    protected virtual string? TrustedProxy => null;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environment);
        builder.UseSetting("ConnectionStrings:Hms", $"Data Source={_dbPath};Pooling=False");
        builder.UseSetting("Hms:SeedDemoData", "true");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("Hms:SignInsPerMinute", SignInsPerMinute.ToString());
        if (TrustedProxy is not null) builder.UseSetting("Hms:TrustedProxies:0", TrustedProxy);
        // The in-memory test server has no client address; give every request 127.0.0.1.
        builder.ConfigureServices(s => s.AddSingleton<IStartupFilter, LoopbackAddress>());
    }

    public void ForgetFailedSignIns() => Services.GetRequiredService<SignInGuard>().Clear();

    public T WithDb<T>(Func<HmsDb, T> work)
    {
        using var scope = Services.CreateScope();
        return work(scope.ServiceProvider.GetRequiredService<HmsDb>());
    }

    public async Task<HttpClient> PatientAsync(int id = DemoData.PatientAsha, string code = DemoData.AshaCode)
    {
        var client = CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/patient", new { patientId = id, accessCode = code });
        res.EnsureSuccessStatusCode();
        return Authorize(client, await res.Content.ReadFromJsonAsync<Token>());
    }

    public async Task<HttpClient> StaffAsync(string userName)
    {
        var client = CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/staff", new { userName, password = DemoData.StaffPassword });
        res.EnsureSuccessStatusCode();
        return Authorize(client, await res.Content.ReadFromJsonAsync<Token>());
    }

    private static HttpClient Authorize(HttpClient client, Token? token)
    {
        Assert.NotNull(token);
        Assert.Equal("Bearer", token.TokenType);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        foreach (var f in new[] { _dbPath, _dbPath + "-wal", _dbPath + "-shm" })
            if (File.Exists(f)) File.Delete(f);
    }

    public sealed record Token(string TokenType, string AccessToken, int ExpiresIn);
}

public class StrictRateFactory : HmsFactory
{
    protected override int SignInsPerMinute => 3;
}

public sealed class StrictRateBehindClientFactory : StrictRateFactory
{
    protected override string? TrustedProxy => "127.0.0.1";
}

internal sealed class LoopbackAddress : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
            return nextMiddleware(context);
        });
        next(app);
    };
}

public sealed class DevelopmentFactory : HmsFactory
{
    protected override string Environment => "Development";
}
