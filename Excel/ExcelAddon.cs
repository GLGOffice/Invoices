namespace GLGOffice.Invoices.Services;
public sealed class ExcelAddon : IOfficeAddon,IProductCatalog
{
    public IEnumerable<ToolbarCommand> Commands=>[
        new(AddonAction.SelectCatalog,(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Inventory…" : "საწყობი…"),"Source"),
        new(AddonAction.RefreshCatalog,(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Refresh inventory" : "საწყობის განახლება"),"Refresh",true)];
    public IReadOnlyList<Product> Load(string path)=>Warehouse.Read(path);
}
