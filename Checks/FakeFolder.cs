using GLGOffice.Sync.Abstractions;
sealed class FakeFolder : IRemoteFolder
{
    public Dictionary<string,byte[]> Files=new();
    public Task<List<Entry>> List(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Files.Keys.Select(n=>new Entry(n,n,"1")).ToList());
    }
    public Task<byte[]> Get(Entry entry,CancellationToken ct)=>Task.FromResult(Files[entry.Name]);
    public Task Put(string name,byte[] data,Entry? previous,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Files[name]=data;
        return Task.CompletedTask;
    }
}
