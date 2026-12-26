namespace GLGOffice.Invoices.Services;

public enum AddonAction { Connect, SelectCatalog, RefreshCatalog }
public sealed record ToolbarCommand(AddonAction Action,string Label,string Icon,bool Compact=false);
public interface IOfficeAddon
{
    IEnumerable<ToolbarCommand> Commands {get;}
}
public interface IProductCatalog
{
    IReadOnlyList<Product> Load(string path);
}
