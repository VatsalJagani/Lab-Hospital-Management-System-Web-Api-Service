using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hms.Api.Tests;

internal static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static async Task<T> GetJsonAsync<T>(this HttpClient client, string url)
    {
        var res = await client.GetAsync(url, TestContext.Current.CancellationToken);
        Assert.True(res.IsSuccessStatusCode, $"GET {url} gave {(int)res.StatusCode}");
        return (await res.Content.ReadFromJsonAsync<T>(Options, TestContext.Current.CancellationToken))!;
    }

    public static async Task<JsonElement> ProblemAsync(this HttpResponseMessage res) =>
        await res.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
