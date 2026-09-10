using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// Pass D: shared JSON options for integration tests.
///
/// The API registers <see cref="JsonStringEnumConverter"/> globally
/// (see <c>Program.cs</c>), which means every enum field on every DTO
/// is serialised as its string name on the wire ("High", "Assigned",
/// "Admin"). The <c>HttpClient</c> created by
/// <c>WebApplicationFactory</c> uses the .NET default JSON options
/// (integers for enums), so deserialising a response without applying
/// the same converter would throw <c>JsonException</c>.
///
/// All controller integration tests should use
/// <see cref="ReadJsonAsync{T}(HttpContent, CancellationToken)"/>
/// instead of the parameterless <c>ReadFromJsonAsync&lt;T&gt;()</c>
/// overload so the deserialiser is configured to match the server.
/// </summary>
internal static class TestJson
{
    public static readonly JsonSerializerOptions Options = BuildOptions();

    private static JsonSerializerOptions BuildOptions()
    {
        var o = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        o.Converters.Add(new JsonStringEnumConverter());
        return o;
    }

    public static Task<T?> ReadJsonAsync<T>(this HttpContent content, CancellationToken ct = default)
        => content.ReadFromJsonAsync<T>(Options, ct);
}
