using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace GLGOffice.Clients;

// RS.ge returns text, including the date and Georgian yes/no flags. Preserve the
// supplied values. Status, VAT registration and directory flags are independent.
public sealed record TaxpayerInfo(string TaxId, string FullName, string? Status = null,
    string? RegisteredSubject = null, string? StartDate = null, string? VatPayer = null,
    string? Mortgage = null, string? Sequestration = null, string? AdditionalStatus = null,
    string? NonResident = null);

public sealed class TaxpayerLookup(HttpClient? http = null)
{
    static readonly HttpClient Shared = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 1024 * 1024 };
    static bool English => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    public async Task<string> NameAsync(string id, CancellationToken token = default) =>
        (await GetAsync(id, token).ConfigureAwait(false)).FullName;

    public async Task<TaxpayerInfo> GetAsync(string id, CancellationToken token = default)
    {
        id = id.Trim();
        if (!RegistrySearch.IsTaxId(id))
            throw new ArgumentException(English ? "Enter a VAT ID with 9 or 11 digits." : "ს/კ უნდა შეიცავდეს 9 ან 11 ციფრს.");
        using var result = await (http ?? Shared).PostAsJsonAsync(
            "https://xdata.rs.ge/TaxPayer/RSPublicInfo", new Dictionary<string,string> { ["IdentCode"] = id }, token)
            .ConfigureAwait(false);
        result.EnsureSuccessStatusCode();
        try
        {
            using var json = await result.Content.ReadFromJsonAsync<JsonDocument>(token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return Read(id, json?.RootElement ?? default);
        }
        catch (JsonException ex) { throw Unexpected(ex); }
    }

    static InvalidDataException Unexpected(Exception? cause = null) => new(English
        ? "Unexpected response from RS.ge. Try again later."
        : "RS.ge-დან მიღებული პასუხი გაუგებარია. სცადეთ მოგვიანებით.", cause);

    static TaxpayerInfo Read(string id, JsonElement root)
    {
        static InvalidDataException Missing() => new(English
            ? "RS.ge • No name found." : "RS.ge • სახელი ვერ მოიძებნა.");

        // Error objects and records with a null name can both arrive with HTTP 200.
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Status", out var error))
            throw new InvalidDataException((English ? "RS.ge lookup failed. " : "RS.ge-ზე ძიება ვერ მოხერხდა. ") + error);
        if (root.ValueKind != JsonValueKind.Array) throw Unexpected();
        if (root.GetArrayLength() == 0) throw Missing();
        if (root.GetArrayLength() != 1 || root[0].ValueKind != JsonValueKind.Object) throw Unexpected();
        var row = root[0];
        string? Field(string key)
        {
            if (!row.TryGetProperty(key, out var value) || value.ValueKind == JsonValueKind.Null) return null;
            if (value.ValueKind != JsonValueKind.String) throw Unexpected();
            return value.GetString()?.Trim() is { Length: > 0 } text ? text : null;
        }
        return new(id, Field("FullName") ?? throw Missing(), Field("Status"), Field("RegisteredSubject"),
            Field("StartDate"), Field("VatPayer"), Field("Mortgage"), Field("Sequestration"),
            Field("AdditionalStatus"), Field("NonResident"));
    }
}
