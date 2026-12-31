using GLGOffice.Invoices.Services;
namespace GLGOffice.Invoices.Forms;
public delegate IReadOnlyDictionary<SyncConflict,SyncChoice>? ShowSyncReview(
    IWin32Window owner,string folder,IReadOnlyList<SyncConflict> conflicts);

public interface ICloudAddon:IOfficeAddon
{
    void Manage(IWin32Window owner,Workspace workspace,Func<string,Image> icons,ShowSyncReview? review=null);
}
public sealed class DriveAddon:ICloudAddon
{
    public IEnumerable<ToolbarCommand> Commands=>[new(AddonAction.Connect,"Google Drive","Drive")];
    public void Manage(IWin32Window owner,Workspace workspace,Func<string,Image> icons,ShowSyncReview? review=null)
    {
        using var dialog=new DriveDialog(workspace,Path.GetDirectoryName(workspace.Root)!,icons,review);
        dialog.ShowDialog(owner);
    }
}
