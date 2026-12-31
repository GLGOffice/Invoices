using System.Security.Cryptography;
using System.Text.Json;

namespace GLGOffice.Clients;

/// <summary>Tracks values read by one editor independently of clock order and mutable model references.</summary>
public sealed class RecordSnapshot<T,TKey>(IEnumerable<T> records, Func<T,TKey> key) where TKey:notnull where T:class
{
    readonly Dictionary<TKey,string> revision=records.ToDictionary(key,Fingerprint);
    static string Fingerprint(T record)=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(record)));

    // Call under the directory writer lease. Missing rows in an edit are not
    // deletion commands. Archiving is an explicit change to a client.
    public List<T> Reconcile(IEnumerable<T> edited,IEnumerable<T> disk,string file,Func<T,string> label)
    {
        var result=disk.ToDictionary(key);
        foreach(var row in edited)
        {
            var id=key(row);
            var before=revision.GetValueOrDefault(id);
            var proposed=Fingerprint(row);
            if(proposed==before)continue;
            var latest=result.TryGetValue(id,out var current)?Fingerprint(current):null;
            if(latest==proposed)continue;
            if(latest!=before)
            {
                var message=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ka"
                    ? "ჩანაწერი სხვაგან შეიცვალა. ცვლილებები არ შენახულა. დააკოპირეთ ცვლილებები და ხელახლა გახსენით მონაცემები."
                    : "This record changed elsewhere. Nothing was saved. Copy your edits and reopen the data.";
                throw new IOException($"{file} • {label(row)}{Environment.NewLine}{message}");
            }
            result[id]=row;
        }
        return result.Values.ToList();
    }
}
