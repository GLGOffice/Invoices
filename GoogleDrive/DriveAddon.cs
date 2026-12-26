using GLGOffice.Invoices.Services;
namespace GLGOffice.Invoices.Forms;
public interface ICloudAddon:IOfficeAddon
{
    void Manage(IWin32Window owner,Workspace workspace,Func<string,Image> icons);
}
public sealed class DriveAddon:ICloudAddon
{
    public IEnumerable<ToolbarCommand> Commands=>[new(AddonAction.Connect,"Google Drive","Drive")];
    public void Manage(IWin32Window owner,Workspace workspace,Func<string,Image> icons)
    {
        using var dialog=new DriveDialog(workspace,Path.GetDirectoryName(workspace.Root)!,icons);
        dialog.ShowDialog(owner);
    }
}
