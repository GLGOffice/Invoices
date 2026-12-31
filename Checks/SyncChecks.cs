using GLGOffice.Clients;
using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Pricing;
using GLGOffice.Invoices.Services;

internal static class SyncChecks
{
    internal static async Task Run(string folder,string source,Action<bool,string> check)
    {
        var mirror=new Workspace(Path.Combine(folder,"review"));
        mirror.Select("test","folder");
        var firstFolder=new Library{Account="test",Folder="folder"};
        var secondFolder=new Library{Account="test",Folder="another"};
        var preference=Path.Combine(folder,"review","Library.xml");
        Directory.CreateDirectory(preference); // Force preference persistence to fail.
        bool failed=false;
        try { mirror.SelectAndRemember(secondFolder); }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { failed=true; }
        check(failed&&mirror.Matches(firstFolder)&&!mirror.Matches(secondFolder),
            "A failed folder preference write cannot point an old remote at a different local mirror");
        Directory.Delete(preference);
        mirror.SelectAndRemember(secondFolder);
        check(mirror.Matches(Documents.Load<Library>(preference))&&mirror.Matches(secondFolder),
            "The persisted sync identity and active mirror switch together");
        mirror.SelectAndRemember(firstFolder);
        var remote=new FakeFolder();
        var progress=new Progress<string>();
        Task<List<string>> Sync(Func<IReadOnlyList<SyncConflict>,IReadOnlyDictionary<SyncConflict,SyncChoice>?>? choose=null,
            CancellationToken token=default) => mirror.Sync(remote,progress,token,
                choose==null?null:(rows,_)=>Task.FromResult(choose(rows)));
        string FileFor(string name)=>Path.Combine(mirror.Cache,name);
        byte[] Bill(string note)
        {
            var bill=Documents.Load<InvoiceType>(source);
            bill.Note=note;
            string path=Path.Combine(folder,"variant.xml");
            Documents.Write(path,bill);
            return File.ReadAllBytes(path);
        }
        var a=Bill("local");
        var b=Bill("drive");
        var original=Documents.Load<InvoiceType>(source);
        var changedLine=Documents.Load<InvoiceType>(source);
        changedLine.Items[0].Quantity++;
        var amount=SyncConflict.Invoice("items.xml",original,changedLine).Differences.Single();
        changedLine.Items[0].Name="Another product";
        check(amount.ProductName==original.Items[0].Name&&amount.Article==original.Items[0].Article&&
            SyncConflict.Invoice("items.xml",original,changedLine).Differences.All(d=>d.ProductName==null),
            "A reused SKU cannot label a different product as the same invoice line");
        string[] names=["one.xml","two.xml","skip.xml"];
        foreach(var name in names) {
            File.WriteAllBytes(FileFor(name),a);
            remote.Files[name]=b;
        }
        remote.Files["download.xml"]=b;
        var log=await Sync(rows=>{
            bool refused=false;
            try { mirror.SelectAndRemember(secondFolder); } catch(IOException){refused=true;}
            check(refused&&mirror.Matches(firstFolder)&&mirror.Matches(Documents.Load<Library>(preference)),
                "Changing folders during review cannot redirect sync");
            check(rows.Count==3&&rows.All(r=>r.Kind==SyncKind.Invoice&&r.Differences.Single()==new SyncDifference("Note","local","drive")),
                "First-sync mismatches expose the actual changes");
            return null;
        });
        check(log.Count==1&&!File.Exists(FileFor("download.xml"))&&!Directory.Exists(Path.Combine(mirror.Root,"State"))&&
            names.All(n=>File.ReadAllBytes(FileFor(n)).SequenceEqual(a)&&remote.Files[n].SequenceEqual(b)),
            "Review cancellation leaves files and baselines unchanged");
        log=await Sync(rows=>rows.ToDictionary(x=>x,x=>x.Name switch {
            "one.xml"=>SyncChoice.Local,"two.xml"=>SyncChoice.Drive,_=>SyncChoice.Skip
        }));
        check(remote.Files[names[0]].SequenceEqual(a)&&File.ReadAllBytes(FileFor(names[1])).SequenceEqual(b)&&
            remote.Files[names[2]].SequenceEqual(b)&&File.ReadAllBytes(FileFor(names[2])).SequenceEqual(a)&&
            File.Exists(FileFor("download.xml")),"Use local, use Drive, skip and automatic download together");
        string backups=Path.Combine(mirror.Root,"Backups");
        check(Directory.GetFiles(backups,"*.xml",SearchOption.AllDirectories).Length==4,
            "Both originals backed up for both overwrites");
        bool again=false;
        await Sync(rows=>{
            again=rows.Count==1&&rows[0].Name==names[2];
            return rows.ToDictionary(x=>x,_=>SyncChoice.Local);
        });
        check(again&&(await Sync()).Count==0,"Skipped conflicts recur and confirmed choices converge");

        string changed=names[0];
        var newer=Bill("concurrent edit");
        File.WriteAllBytes(FileFor(changed),Bill("another edit"));
        remote.Files[changed]=b;
        log=await Sync(rows=>{
            remote.Files[changed]=newer; // same simulated Drive version, different bytes
            return rows.ToDictionary(x=>x,_=>SyncChoice.Local);
        });
        check(log.Any(x=>x.StartsWith("! one.xml"))&&remote.Files[changed].SequenceEqual(newer),
            "A changed remote copy cannot be overwritten by a stale choice");
        log=await Sync(rows=>{
            File.WriteAllBytes(FileFor(changed),b);
            return rows.ToDictionary(x=>x,_=>SyncChoice.Drive);
        });
        check(log.Any(x=>x.StartsWith("! one.xml"))&&File.ReadAllBytes(FileFor(changed)).SequenceEqual(b),
            "A changed local copy cannot be overwritten by a stale choice");
        using(var stop=new CancellationTokenSource()) {
            try {
                await Sync(rows=>{stop.Cancel();return rows.ToDictionary(x=>x,_=>SyncChoice.Drive);},stop.Token);
                throw new Exception("Ignored cancelled resolution");
            } catch(OperationCanceledException) {
                check(File.ReadAllBytes(FileFor(changed)).SequenceEqual(b),"Cancellation after decisions prevents writes");
            }
        }
        await Sync(rows=>rows.ToDictionary(x=>x,_=>SyncChoice.Drive));

        var id=Guid.NewGuid();
        var group=Guid.NewGuid();
        DateTime time=new(2026,12,1,10,0,0,DateTimeKind.Utc);
        InvoiceDirectory Records(string value,int amount,int day)=>new(){
            Categories=new(){Records=[new(){Id=group,Label=value,UpdatedUtc=time.AddDays(day)}]},
            Clients=new(){Records=[new(){Id=id,Name="Demo",City=value,CreatedUtc=time,UpdatedUtc=time.AddDays(day),CategoryIds=[group]}]},
            Prices=new(){Records=[new(){ClientId=id,ProductKey="sku:01",Amount=amount,UpdatedUtc=time.AddDays(day)}]}
        };
        void Publish(InvoiceDirectory records) {
            remote.Files["Clients.xml"]=InvoiceDirectory.Encode(records.Clients);
            remote.Files[DirectoryStore.CategoryFile]=InvoiceDirectory.Encode(records.Categories);
            remote.Files["Prices.xml"]=InvoiceDirectory.Encode(records.Prices);
        }
        Records("base",1,0).Save(mirror.Cache);
        await Sync();
        Records("here",2,1).Save(mirror.Cache);
        Publish(Records("there",3,2));
        var originalPrices=remote.Files["Prices.xml"];
        bool all=false;
        log=await Sync(rows=>{
            all=rows.Count==3&&rows.Select(r=>r.Kind).Distinct().Count()==3&&
                rows.Single(r=>r.Kind==SyncKind.Client).Differences.Any(d=>d.Field=="City"&&d.Local=="here"&&d.Drive=="there");
            return rows.ToDictionary(x=>x,x=>x.Kind switch {
                SyncKind.Client=>SyncChoice.Local,SyncKind.Category=>SyncChoice.Drive,_=>SyncChoice.Skip
            });
        });
        check(all&&!log.Any(s=>s.StartsWith('!'))&&mirror.DirectoryData.Categories.Records.Single().Label=="there"&&
            InvoiceDirectory.Parse<ClientList>(remote.Files["Clients.xml"]).Records.Single().City=="here"&&
            mirror.DirectoryData.Clients.Records.Single().City=="here","Directory choices respect older winners and newer winners");
        check(mirror.DirectoryData.Prices.Records.Single().Amount==2&&remote.Files["Prices.xml"].SequenceEqual(originalPrices),
            "Skipped price preserves both copies");
        bool priceOnly=false;
        await Sync(rows=>{
            priceOnly=rows.Count==1&&rows[0].Kind==SyncKind.Price;
            return rows.ToDictionary(x=>x,_=>SyncChoice.Drive);
        });
        check(priceOnly&&mirror.DirectoryData.Prices.Records.Single().Amount==3&&(await Sync()).Count==0,
            "Resolved sidecars and skipped price converge on the next sync");
        var update=Records("here",4,3);
        remote.Files["Prices.xml"]=InvoiceDirectory.Encode(update.Prices);
        var client=mirror.DirectoryData.Clients.Records.Single();
        client.City="independent";
        client.UpdatedUtc=time.AddDays(4);
        mirror.DirectoryData.Save(mirror.Cache);
        await Sync(_=>throw new Exception("Independent changes prompted"));
        check(mirror.DirectoryData.Prices.Records.Single().Amount==4&&
            InvoiceDirectory.Parse<ClientList>(remote.Files["Clients.xml"]).Records.Single().City=="independent",
            "Automatic per-record merge of unrelated edits");
        Records("new local",5,5).Save(mirror.Cache);
        Publish(Records("new remote",6,6));
        log=await Sync(rows=>{
            Records("while reviewing",7,7).Save(mirror.Cache);
            return rows.ToDictionary(x=>x,_=>SyncChoice.Drive);
        });
        check(log.Any(s=>s.StartsWith("! Clients"))&&InvoiceDirectory.Read(mirror.Cache).Prices.Records.Single().Amount==7&&
            InvoiceDirectory.Parse<ClientList>(remote.Files["Clients.xml"]).Records.Single().City=="new remote",
            "Concurrent client edits invalidate the directory review");

        var logos=new Workspace(Path.Combine(folder,"logo-review"));
        logos.Select("demo","logo");
        var drive=new FakeFolder();
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        string namePng=ClientLogo.FileName(png);
        var one=Records("Logo",1,0);
        var profile=one.Clients.Records.Single();
        profile.EntityType=EntityType.Workshop;
        profile.Logo=new(){Href=namePng};
        one.Save(logos.Cache);
        var pathPng=Path.Combine(logos.Cache,namePng);
        File.WriteAllBytes(pathPng,png);
        File.WriteAllBytes(Path.Combine(logos.Cache,"other.png"),png);
        log=await logos.Sync(drive,progress,default);
        check(!log.Any(s=>s.StartsWith('!'))&&drive.Files[namePng].SequenceEqual(png)&&!drive.Files.ContainsKey("other.png"),
            "Sync uploads referenced logos only");
        File.Delete(pathPng);
        drive.Files[namePng]=[0,1,2];
        log=await logos.Sync(drive,progress,default);
        check(log.Any(s=>s.StartsWith("! Clients"))&&!File.Exists(pathPng),"Reject corrupt Drive logo before storing it");
        drive.Files[namePng]=png;
        await logos.Sync(drive,progress,default);
        check(File.ReadAllBytes(pathPng).SequenceEqual(png)&&(await logos.Sync(drive,progress,default)).Count==0,
            "Restore missing linked image and converge without duplicates");
        var remoteProfile=InvoiceDirectory.Parse<ClientList>(drive.Files["Clients.xml"]);
        var changedProfile=remoteProfile.Records.Single();
        changedProfile.Logo=new(){Data=png};
        changedProfile.EntityType=EntityType.Government;
        drive.Files["Clients.xml"]=InvoiceDirectory.Encode(remoteProfile);
        var details=SyncConflict.ClientRecord(profile,changedProfile).Differences;
        check(details.Any(x=>x.Field=="Logo.Data"&&x.Drive!.StartsWith("PNG")&&x.Drive.Length<60)&&
            details.Any(x=>x.Field=="EntityType"&&x.Local=="Workshop"&&x.Drive=="Government"),
            "Review shows logo digest and named entity types without Base64");
        File.Delete(pathPng);
        profile.Name="Local";
        profile.UpdatedUtc=time.AddDays(1);
        one.Save(logos.Cache);
        await logos.Sync(drive,progress,default,(rows,_)=>Task.FromResult<IReadOnlyDictionary<SyncConflict,SyncChoice>?>(
            rows.ToDictionary(r=>r,r=>SyncChoice.Skip)));
        check(!File.Exists(pathPng)&&logos.DirectoryData.Clients.Records.Single().Logo?.Href==namePng,"Skip does not transfer unconfirmed images");
        await logos.Sync(drive,progress,default,(rows,_)=>Task.FromResult<IReadOnlyDictionary<SyncConflict,SyncChoice>?>(
            rows.ToDictionary(r=>r,r=>SyncChoice.Drive)));
        var synced=InvoiceDirectory.Read(logos.Cache).Clients.Records.Single();
        check(synced.EntityType==EntityType.Government&&synced.Logo?.Data?.SequenceEqual(png)==true,
            "Selected embedded logo and enum survive directory conflict resolution");
    }
}
