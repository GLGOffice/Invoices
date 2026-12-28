using GLGOffice.Invoices.Models;

namespace GLGOffice.Invoices.Services;

public sealed record ArchivedInvoice(string Path, InvoiceType Bill, string Revision)
{
    public decimal Amount { get; } = Bill.Items.Sum(line=>line.Quantity*line.UnitPrice);
    public string FileName => System.IO.Path.GetFileName(Path);
}

public sealed record ArchiveResult(List<ArchivedInvoice> Entries,List<string> Skipped);

// Only the current local workspace or the synchronized mirror selected by the Drive add-on.
public static class InvoiceArchive
{
    public static ArchiveResult Scan(string folder,CancellationToken token)
    {
        var result=new ArchiveResult([],[]);
        var options=new EnumerationOptions{RecurseSubdirectories=false,AttributesToSkip=FileAttributes.ReparsePoint,
            MatchCasing=MatchCasing.CaseInsensitive,IgnoreInaccessible=false};
        foreach(var path in Directory.EnumerateFiles(folder,"*.xml",options))
        {
            token.ThrowIfCancellationRequested();
            if(Workspace.Reserved(Path.GetFileName(path)))continue;
            try
            {
                using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
                var data=Documents.Read<InvoiceType>(stream);
                stream.Position=0;
                string hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
                result.Entries.Add(new(path,data,hash));
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or
                System.Xml.XmlException or System.Xml.Schema.XmlSchemaException or InvalidOperationException or OverflowException or FormatException)
            {
                result.Skipped.Add(Path.GetFileName(path)+" — "+ex.GetBaseException().Message);
            }
        }
        return result;
    }
}
