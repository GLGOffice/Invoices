using System.Net.Http.Json;
using System.Text.Json;

namespace GLGOffice.Clients;

public sealed class TaxpayerLookup(HttpClient? http = null)
{
    static readonly HttpClient Shared = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 1024 * 1024 };

    public async Task<string> NameAsync(string id, CancellationToken token = default)
    {
        id = id.Trim();
        if (id.Length is not (9 or 11) || !id.All(char.IsAsciiDigit))
            throw new ArgumentException("ს/კ უნდა შეიცავდეს 9 ან 11 ციფრს.");
        using var result = await (http ?? Shared).PostAsJsonAsync(
            "https://xdata.rs.ge/TaxPayer/RSPublicInfo", new Dictionary<string,string> { ["IdentCode"] = id }, token);
        result.EnsureSuccessStatusCode();
        using var json = await result.Content.ReadFromJsonAsync<JsonDocument>(token)
            ?? throw new InvalidDataException("RS.ge");
        var root = json.RootElement;
        if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() == 1 &&
            root[0].TryGetProperty("FullName", out var name) && name.GetString()?.Trim() is { Length: > 0 } value)
            return value;
        var code = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Status", out var status)
            ? status.ToString() : "";
        throw new InvalidDataException("RS.ge • სახელი ვერ მოიძებნა. " + code);
    }
}
