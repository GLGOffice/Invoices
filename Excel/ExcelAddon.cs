namespace GLGOffice.Invoices.Services;
public sealed class ExcelAddon : IOfficeAddon,IProductCatalog
{
    public IEnumerable<ToolbarCommand> Commands=>[
        new(AddonAction.SelectCatalog,"საწყობი…","Source"),
        new(AddonAction.RefreshCatalog,"საწყობის განახლება","Refresh",true)];
    public IReadOnlyList<Product> Load(string path)=>Warehouse.Read(path);
}
