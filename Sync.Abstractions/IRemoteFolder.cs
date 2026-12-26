namespace GLGOffice.Sync.Abstractions;

public record Entry(string Id,string Name,string Version);
public interface IRemoteFolder
{
    Task<List<Entry>> List(CancellationToken token);
    Task<byte[]> Get(Entry entry,CancellationToken token);
    Task Put(string name,byte[] data,Entry? previous,CancellationToken token);
}

