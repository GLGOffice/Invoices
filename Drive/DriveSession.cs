using GLGOffice.Sync.Abstractions;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Util.Store;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Runtime.Versioning;

namespace GLGOffice.Drive;

[SupportedOSPlatform("windows")]
internal sealed class Vault(string dir) : IDataStore
{
    string PathFor<T>(string key) => Path.Combine(dir,Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(typeof(T).Name+":"+key)))+".bin");
    public Task ClearAsync(){if(Directory.Exists(dir))Directory.Delete(dir,true);return Task.CompletedTask;}
    public Task DeleteAsync<T>(string key){if(Directory.Exists(dir))File.Delete(PathFor<T>(key));return Task.CompletedTask;}
    public Task<T> GetAsync<T>(string key)=>Task.FromResult(File.Exists(PathFor<T>(key))?Read<T>(PathFor<T>(key)):default!);
    public Task StoreAsync<T>(string key,T value){Write(PathFor<T>(key),value);return Task.CompletedTask;}
    public static T Read<T>(string path)=>Newtonsoft.Json.JsonConvert.DeserializeObject<T>(System.Text.Encoding.UTF8.GetString(
        ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser)))!;
    public static void Write<T>(string path,T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var bytes=System.Text.Encoding.UTF8.GetBytes(Newtonsoft.Json.JsonConvert.SerializeObject(value));
        File.WriteAllBytes(path+".tmp",ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
        File.Move(path+".tmp",path,true);
    }
}

[SupportedOSPlatform("windows")]
public sealed class DriveSession(string home) : IDisposable
{
    record Config(string Id,string Secret,bool Full);
    string ConfigPath=>Path.Combine(home,"oauth.bin");
    readonly Vault vault=new(Path.Combine(home,"credentials"));
    readonly HttpClient http=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(90),MaxResponseContentBufferSize=16000000};
    UserCredential? credential;
    public string? Email {get;private set;}
    public bool Configured=>File.Exists(ConfigPath);
    public bool FullAccess {get;private set;}
    public async Task Connect(string? json,bool full,CancellationToken ct)
    {
        Config cfg;
        if(json!=null)
        {
            using var doc=JsonDocument.Parse(File.ReadAllText(json));
            var p=doc.RootElement.GetProperty("installed");
            cfg=new(p.GetProperty("client_id").GetString()!,p.GetProperty("client_secret").GetString()!,full);
            await vault.ClearAsync();
        }
        else cfg=Vault.Read<Config>(ConfigPath);
        var init=new GoogleAuthorizationCodeFlow.Initializer{ClientSecrets=new ClientSecrets{ClientId=cfg.Id,ClientSecret=cfg.Secret}};
        string scope="https://www.googleapis.com/auth/"+(cfg.Full?"drive":"drive.file");
        try
        {
            credential=await GoogleWebAuthorizationBroker.AuthorizeAsync(init,[scope],"desktop",true,ct,vault,new LocalServerCodeReceiver());
            var me=await Json(HttpMethod.Get,"about?fields=user(emailAddress)",null,ct);
            ct.ThrowIfCancellationRequested();
            Email=me.GetProperty("user").GetProperty("emailAddress").GetString()!;
            FullAccess=cfg.Full;
            Vault.Write(ConfigPath,cfg);
        }
        catch{credential=null;Email=null;if(json!=null)await vault.ClearAsync();throw;}
    }
    public async Task Disconnect(CancellationToken ct)
    {
        try{if(credential!=null)await credential.RevokeTokenAsync(ct);}
        finally{credential=null;Email=null;File.Delete(ConfigPath);await vault.ClearAsync();}
    }
    internal async Task<HttpResponseMessage> Send(HttpMethod method,string path,HttpContent? content,CancellationToken ct,string? etag=null)
    {
        var auth=credential??throw new InvalidOperationException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Google Drive — Sign in to your account." : "Google Drive — შედით ანგარიშზე."));
        using var request=new HttpRequestMessage(method,"https://www.googleapis.com/"+path){Content=content};
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",await auth.GetAccessTokenForRequestAsync(null,ct));
        if(etag!=null)request.Headers.TryAddWithoutValidation("If-Match",etag);
        var result=await http.SendAsync(request,ct);
        if(!result.IsSuccessStatusCode)
        {
            var message=$"Google Drive • {(int)result.StatusCode} {result.ReasonPhrase}";
            result.Dispose();
            throw new IOException(message);
        }
        return result;
    }
    internal async Task<JsonElement> Json(HttpMethod method,string path,object? data,CancellationToken ct)
    {
        using var result=await Send(method,"drive/v3/"+path,data==null?null:JsonContent.Create(data),ct);
        return await result.Content.ReadFromJsonAsync<JsonElement>(ct);
    }
    const string Mime="application/vnd.google-apps.folder";
    internal static string Id(string id)=>id.Length>0&&id.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-'||c=='_')?id:throw new InvalidDataException("Drive ID");
    internal async Task<List<Entry>> Query(string condition,CancellationToken ct)
    {
        List<Entry> items=[];
        string? next=null;
        do
        {
            var res=await Json(HttpMethod.Get,"files?fields=nextPageToken,incompleteSearch,files(id,name,version)&pageSize=1000&supportsAllDrives=true&includeItemsFromAllDrives=true&q="+Uri.EscapeDataString("trashed=false and "+condition)+(next==null?"":"&pageToken="+Uri.EscapeDataString(next)),null,ct);
            if(res.TryGetProperty("incompleteSearch",out var partial)&&partial.GetBoolean())throw new IOException("Incomplete Drive listing");
            foreach(var f in res.GetProperty("files").EnumerateArray())
                items.Add(new(Id(f.GetProperty("id").GetString()!),f.GetProperty("name").GetString()!,f.GetProperty("version").ToString()));
            next=res.TryGetProperty("nextPageToken",out var t)?t.GetString():null;
        }while(next!=null);
        return items;
    }
    public Task<List<Entry>> Folders(CancellationToken ct)=>Query($"mimeType='{Mime}'",ct);
    public async Task<Entry> Create(string name,CancellationToken ct)
    {
        var r=await Json(HttpMethod.Post,"files?fields=id",new{name,mimeType=Mime},ct);
        return new(Id(r.GetProperty("id").GetString()!),name,"");
    }
    public IRemoteFolder Folder(string id)=>new DriveFolder(this,Id(id));
    public void Dispose()=>http.Dispose();
}

[SupportedOSPlatform("windows")]
internal sealed class DriveFolder(DriveSession session,string folder) : IRemoteFolder
{
    public async Task<List<Entry>> List(CancellationToken ct)
    {
        var meta=await session.Json(HttpMethod.Get,$"files/{folder}?supportsAllDrives=true&fields=id,trashed,mimeType",null,ct);
        if(meta.GetProperty("trashed").GetBoolean()||meta.GetProperty("mimeType").GetString()!="application/vnd.google-apps.folder")throw new IOException("Drive folder unavailable");
        return await session.Query($"'{folder}' in parents and mimeType!='application/vnd.google-apps.folder'",ct);
    }
    public async Task<byte[]> Get(Entry entry,CancellationToken ct)
    {
        using var r=await session.Send(HttpMethod.Get,$"drive/v3/files/{DriveSession.Id(entry.Id)}?alt=media&supportsAllDrives=true",null,ct);
        return await r.Content.ReadAsByteArrayAsync(ct);
    }
    public async Task Put(string name,byte[] data,Entry? previous,CancellationToken ct)
    {
        var media=new ByteArrayContent(data);
        media.Headers.ContentType=new(name.EndsWith(".png",StringComparison.Ordinal)?"image/png":"application/xml");
        if(previous!=null)
        {
            var id=DriveSession.Id(previous.Id);
            using var check=await session.Send(HttpMethod.Get,$"drive/v3/files/{id}?supportsAllDrives=true&fields=version,parents,trashed",null,ct);
            var meta=await check.Content.ReadFromJsonAsync<JsonElement>(ct);
            if(meta.GetProperty("version").ToString()!=previous.Version||meta.GetProperty("trashed").GetBoolean()||
                !meta.GetProperty("parents").EnumerateArray().Any(p=>p.GetString()==folder))throw new IOException("Drive conflict: "+name);
            using var updated=await session.Send(HttpMethod.Patch,$"upload/drive/v3/files/{id}?uploadType=media&supportsAllDrives=true",media,ct,check.Headers.ETag?.ToString());
        }
        else
        {
            using var multipart=new MultipartContent("related"){JsonContent.Create(new{name,parents=new[]{folder}}),media};
            using var added=await session.Send(HttpMethod.Post,"upload/drive/v3/files?uploadType=multipart&supportsAllDrives=true",multipart,ct);
        }
    }
}
