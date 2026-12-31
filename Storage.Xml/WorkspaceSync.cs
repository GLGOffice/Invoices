using GLGOffice.Clients;
using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Pricing;
using GLGOffice.Sync.Abstractions;
using System.Text;

namespace GLGOffice.Invoices.Services;

public partial class Workspace
{
    static string Message(string en,string ka)=>
        System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en"?en:ka;
    static byte[]? ReadIfPresent(string path)=>File.Exists(path)?File.ReadAllBytes(path):null;
    static string? Digest(byte[]? data)=>data==null?null:Hash(data);
    static ILookup<string,Entry> Index(List<Entry> list)=>
        list.Where(e=>Safe(e.Name)||ClientLogo.IsFileName(e.Name)).ToLookup(e=>e.Name,StringComparer.OrdinalIgnoreCase);
    static Entry? FindEntry(ILookup<string,Entry> entries,string name)=>
        entries[name].Count()>1 ? throw new IOException(Message("Duplicate names in the remote folder","დისტანციურ საქაღალდეში სახელი მეორდება")) :
        entries[name].SingleOrDefault();
    static void CheckSnapshot(bool matches)
    {
        if(!matches) throw new IOException(Message("A copy changed during review. Sync again.",
            "განხილვისას ასლი შეიცვალა. გაიმეორეთ სინქრონიზაცია."));
    }

    sealed record InvoiceChange(string Name,Entry? Entry,string State,string? Local,string? Cloud,
        byte[]? Download,SyncConflict? Conflict);
    sealed record Pair(string Name,Entry? Entry,byte[]? Local,byte[]? Cloud);
    sealed record DirectoryPlan(Pair[] Files,DirectoryComparison Comparison,InvoiceDirectory Current,
        InvoiceDirectory Remote,string State,byte[]? Baseline,bool Legacy);

    public Task<List<string>> Sync(IRemoteFolder remote,IProgress<string> progress,CancellationToken ct)=>
        Sync(remote,progress,ct,null);

    public async Task<List<string>> Sync(IRemoteFolder remote,IProgress<string> progress,CancellationToken ct,
        SyncReviewer? review)
    {
        EnterWorkspace();
        try { return await SyncActive(remote,progress,ct,review); }
        finally { LeaveWorkspace(); }
    }

    async Task<List<string>> SyncActive(IRemoteFolder remote,IProgress<string> progress,CancellationToken ct,
        SyncReviewer? review)
    {
        string root=Root;
        var entries=Index(await remote.List(ct));
        var names=entries.Select(x=>x.Key).Where(Safe).Concat(Directory.GetFiles(Cache).Select(f=>Path.GetFileName(f)).Where(Safe))
            .Distinct(StringComparer.OrdinalIgnoreCase).Where(n=>!Reserved(n));
        List<string> messages=[];
        List<InvoiceChange> invoices=[];
        List<SyncConflict> conflicts=[];
        DirectoryPlan? directory=null;

        // Build a read-only review before transferring any file or advancing any baseline.
        foreach(string name in names)
        {
            ct.ThrowIfCancellationRequested();
            progress.Report(name);
            try
            {
                var entry=FindEntry(entries,name);
                var state=Path.Combine(root,"State",Hash(Encoding.UTF8.GetBytes(name.ToUpperInvariant())));
                var baseline=File.Exists(state)?File.ReadAllText(state):null;
                var local=ReadIfPresent(Path.Combine(Cache,name));
                var cloud=entry==null?null:await remote.Get(entry,ct);
                var a=Digest(local);
                var b=Digest(cloud);
                var left=local==null?null:Documents.Read<InvoiceType>(new MemoryStream(local));
                if(a==b) {
                    if(a!=null&&a!=baseline) invoices.Add(new(name,entry,state,a,b,null,null));
                    continue;
                }
                var right=cloud==null?null:Documents.Read<InvoiceType>(new MemoryStream(cloud));
                SyncConflict? conflict=null;
                if(left!=null&&right!=null&&a!=baseline&&b!=baseline) {
                    conflict=SyncConflict.Invoice(name,left,right);
                    conflicts.Add(conflict);
                }
                // Retain only the bytes needed for one-sided downloads.
                invoices.Add(new(name,entry,state,a,b,local==null||a==baseline?cloud:null,conflict));
            }
            catch(Exception e) when(e is not OperationCanceledException) { Error(name,e); }
        }
        try {
            ct.ThrowIfCancellationRequested();
            directory=await CompareDirectory(entries,remote,ct);
            if(directory!=null) conflicts.AddRange(directory.Comparison.Conflicts);
        }
        catch(Exception e) when(e is not OperationCanceledException) { Error("Clients.xml / Prices.xml",e); }

        ct.ThrowIfCancellationRequested();
        IReadOnlyDictionary<SyncConflict,SyncChoice> choices=new Dictionary<SyncConflict,SyncChoice>();
        if(conflicts.Count>0 && review!=null) {
            var result=await review(conflicts.AsReadOnly(),ct);
            ct.ThrowIfCancellationRequested();
            if(result==null) {
                messages.Add(Message("Sync cancelled. No changes were made.","სინქრონიზაცია გაუქმდა. ცვლილებები არ არის."));
                return messages;
            }
            choices=new Dictionary<SyncConflict,SyncChoice>(result);
            if(choices.Values.Any(v=>!Enum.IsDefined(v))) throw new InvalidDataException("Invalid sync choice");
            entries=Index(await remote.List(ct));
        }
        ct.ThrowIfCancellationRequested();
        CheckSnapshot(root==Root);
        Directory.CreateDirectory(Path.Combine(root,"State"));
        string backup=Path.Combine(root,"Backups","Sync-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..8]);
        foreach(var item in invoices)
        {
            ct.ThrowIfCancellationRequested();
            try {
                var action=item.Conflict==null ? (item.Download==null?SyncChoice.Local:SyncChoice.Drive)
                    : choices.GetValueOrDefault(item.Conflict,SyncChoice.Skip);
                if(action==SyncChoice.Skip && review!=null) { Skipped(item.Name); continue; }
                CheckSnapshot(root==Root);
                string file=Path.Combine(Cache,item.Name);
                CheckSnapshot(FindEntry(entries,item.Name)==item.Entry);
                var local=ReadIfPresent(file);
                CheckSnapshot(Digest(local)==item.Local);
                var next=action==SyncChoice.Drive?item.Download:local;
                if(item.Conflict!=null) {
                    var cloud=await remote.Get(item.Entry!,ct);
                    ct.ThrowIfCancellationRequested();
                    CheckSnapshot(Hash(cloud)==item.Cloud&&Digest(ReadIfPresent(file))==item.Local);
                    if(action==SyncChoice.Skip) {
                        // Preserve the original non-interactive conflict-copy contract.
                        Directory.CreateDirectory(Path.Combine(root,"Conflicts"));
                        InvoiceDirectory.Atomic(Path.Combine(root,"Conflicts",item.Cloud+".xml"),cloud);
                        messages.Add("! "+item.Name+" — Conflict • ../Conflicts/"+item.Cloud+".xml");
                        continue;
                    }
                    Backup(backup,item.Name,local,cloud);
                    next=action==SyncChoice.Local?local:cloud;
                }
                ct.ThrowIfCancellationRequested();
                if(item.Local!=item.Cloud) {
                    progress.Report(item.Name);
                    CheckSnapshot(Digest(ReadIfPresent(file))==item.Local);
                    if(action==SyncChoice.Local) await remote.Put(item.Name,next!,item.Entry,ct);
                    else
                    {
                        using var writer=InvoiceWriter(file);
                        CheckSnapshot(Digest(ReadIfPresent(file))==item.Local);
                        InvoiceDirectory.Atomic(file,next!);
                    }
                    messages.Add((action==SyncChoice.Local?"↑ ":"↓ ")+item.Name);
                }
                InvoiceDirectory.Atomic(item.State,Encoding.UTF8.GetBytes(Hash(next!)));
            }
            catch(Exception e) when(e is not OperationCanceledException) { Error(item.Name,e); }
        }
        if(directory!=null) {
            foreach(var row in directory.Comparison.Conflicts)
                if(choices.GetValueOrDefault(row,SyncChoice.Skip)==SyncChoice.Skip) Skipped(row.Name);
            try { CheckSnapshot(root==Root); await ApplyDirectory(directory,choices,entries,remote,progress,messages,backup,ct); }
            catch(Exception e) when(e is not OperationCanceledException) { Error("Clients.xml / Prices.xml",e); }
        }
        if(Directory.Exists(backup)) messages.Add(Message("Backups","სარეზერვო ასლები")+" • "+backup);
        return messages;

        void Error(string name,Exception e)=>messages.Add("! "+name+" — "+e.GetBaseException().Message);
        void Skipped(string name)=>messages.Add(Message("Skipped","გამოტოვებულია")+" • "+name);
    }

    static void Backup(string folder,string name,byte[]? local,byte[]? cloud)
    {
        void Write(string source,byte[]? bytes)
        {
            if(bytes==null) return;
            var path=Directory.CreateDirectory(Path.Combine(folder,source));
            InvoiceDirectory.Atomic(Path.Combine(path.FullName,name),bytes);
        }
        Write("Local",local);
        Write("Drive",cloud);
    }

    async Task<DirectoryPlan?> CompareDirectory(ILookup<string,Entry> entries,IRemoteFolder remote,CancellationToken ct)
    {
        string state=Path.Combine(Root,"State","Directory.json");
        byte[]? baseline=ReadIfPresent(state);
        List<Pair> files=[];
        foreach(var name in new[]{DirectoryStore.CategoryFile,"Clients.xml","Prices.xml"}) {
            var entry=FindEntry(entries,name);
            var bytes=entry==null?null:await remote.Get(entry,ct);
            files.Add(new(name,entry,ReadIfPresent(Path.Combine(Cache,name)),bytes));
        }
        Reload();
        if(files.All(p=>p.Local==null&&p.Cloud==null)) return null;
        var categories=files[0].Cloud;
        var contacts=files[1].Cloud;
        var prices=files[2].Cloud;
        if(contacts==null&&prices!=null) throw new InvalidDataException("Missing remote Clients.xml");
        bool legacy=contacts!=null&&Legacy(contacts);
        var data=new InvoiceDirectory();
        if(contacts!=null) {
            if(legacy) data=ConvertBook(Documents.Read<ClientBook>(new MemoryStream(contacts)),DirectoryData);
            else data.Clients=InvoiceDirectory.Parse<ClientList>(contacts);
        }
        if(categories!=null) data.Categories=InvoiceDirectory.Parse<CategoryList>(categories);
        if(prices!=null) {
            var list=InvoiceDirectory.Parse<PriceList>(prices);
            if(legacy) data.Merge(new(){Prices=list});
            else data.Prices=list;
        }
        data.Validate();
        return new(files.ToArray(),new(DirectoryData,data,baseline),DirectoryData,data,state,baseline,legacy);
    }

    async Task ApplyDirectory(DirectoryPlan plan,IReadOnlyDictionary<SyncConflict,SyncChoice> choices,
        ILookup<string,Entry> entries,IRemoteFolder remote,IProgress<string> progress,List<string> messages,
        string backup,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var comparison=plan.Comparison;
        comparison.Resolve(choices);
        bool contested=comparison.Conflicts.Count!=0;
        var changes=new List<(Pair Pair,byte[]? Local,byte[]? Cloud)>();
        foreach(var file in plan.Files) {
            CheckSnapshot(FindEntry(entries,file.Name)==file.Entry);
            if(contested&&file.Entry!=null)
                CheckSnapshot(Digest(await remote.Get(file.Entry,ct))==Digest(file.Cloud));
            byte[] Encode(InvoiceDirectory dir)=>file.Name switch {
                DirectoryStore.CategoryFile=>InvoiceDirectory.Encode(dir.Categories),
                "Clients.xml"=>InvoiceDirectory.Encode(dir.Clients),
                _=>InvoiceDirectory.Encode(dir.Prices)
            };
            var local=Encode(comparison.Local);
            var cloud=Encode(comparison.Drive);
            // Preserve exact bytes and formatting of unchanged or skipped records.
            bool writeLocal=file.Local==null||!local.SequenceEqual(Encode(plan.Current));
            bool writeDrive=file.Cloud==null||plan.Legacy||!cloud.SequenceEqual(Encode(plan.Remote));
            if(writeLocal||writeDrive) changes.Add((file,writeLocal?local:null,writeDrive?cloud:null));
        }

        // A deliberate choice of the older version must survive. Verify the
        // complete reviewed snapshot under the same writer lease as Save().
        using var lease=File.Open(Path.Combine(Cache,".clients.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        CheckSnapshot(Digest(ReadIfPresent(plan.State))==Digest(plan.Baseline));
        foreach(var file in plan.Files)
            CheckSnapshot(Digest(ReadIfPresent(Path.Combine(Cache,file.Name)))==Digest(file.Local));
        ct.ThrowIfCancellationRequested();
        if((contested||plan.Legacy)&&changes.Count>0)
            foreach(var file in plan.Files) Backup(backup,file.Name,file.Local,file.Cloud);

        // A skipped client must not publish its unconfirmed image. Copy only
        // files referenced by the same resolved record on both sides.
        var shared=comparison.Local.Clients.Records.Where(x=>x.Logo?.Href!=null)
            .Select(x=>(x.Id,x.Logo!.Href)).Intersect(comparison.Drive.Clients.Records.Select(x=>(x.Id,x.Logo?.Href)));
        foreach(string name in shared.Select(pair=>pair.Item2!).Distinct()){
            ct.ThrowIfCancellationRequested();
            var entry=FindEntry(entries,name);
            string path=Path.Combine(Cache,name);
            if(File.Exists(path)){
                if(entry!=null) continue;
                var data=ClientLogo.ReadFile(Cache,name);
                progress.Report(name);
                await remote.Put(name,data,null,ct);
                messages.Add("↑ "+name);
            }else{
                if(entry==null)throw new InvalidDataException(Message("Missing logo","ლოგო ვერ მოიძებნა")+" • "+name);
                progress.Report(name);
                var data=await remote.Get(entry,ct);
                ct.ThrowIfCancellationRequested();
                ClientLogo.CheckPng(data);
                CheckSnapshot(ClientLogo.FileName(data)==name);
                InvoiceDirectory.Atomic(path,data);
                messages.Add("↓ "+name);
            }
        }
        ct.ThrowIfCancellationRequested();
        foreach(var change in changes) {
            if(change.Cloud==null) continue;
            ct.ThrowIfCancellationRequested();
            progress.Report(change.Pair.Name);
            await remote.Put(change.Pair.Name,change.Cloud,change.Pair.Entry,ct);
            messages.Add("↑ "+change.Pair.Name);
        }
        ct.ThrowIfCancellationRequested();
        foreach(var change in changes) {
            if(change.Local==null) continue;
            InvoiceDirectory.Atomic(Path.Combine(Cache,change.Pair.Name),change.Local);
            messages.Add("↓ "+change.Pair.Name);
        }
        DirectoryData=InvoiceDirectory.Read(Cache);
        InvoiceDirectory.Atomic(plan.State,comparison.State);
    }
}
