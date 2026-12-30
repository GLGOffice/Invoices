using GLGOffice.Invoices.Forms;
using GLGOffice.Invoices.Presentation;
using GLGOffice.Invoices.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
namespace GLGOffice.Invoices;
internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();
        var home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GLGOffice","Invoices");
        var preference=Path.Combine(home,"language.txt");
        LanguageMenu.Initialize(preference,args);
        var services=new ServiceCollection();
        services.AddSingleton<IInvoiceStorage,XmlInvoices>();
        services.AddSingleton<ExcelAddon>();
        services.AddSingleton<IProductCatalog>(s=>s.GetRequiredService<ExcelAddon>());
        services.AddSingleton<IOfficeAddon>(s=>s.GetRequiredService<ExcelAddon>());
        services.AddSingleton<ICloudAddon,DriveAddon>();
        services.AddSingleton<IOfficeAddon>(s=>s.GetRequiredService<ICloudAddon>());
        services.AddSingleton<MainForm>();
        services.AddSingleton(s=>new InvoicePresenter(s.GetRequiredService<MainForm>(),home,
            s.GetRequiredService<IInvoiceStorage>(),s.GetRequiredService<IProductCatalog>()));
        using var provider=services.BuildServiceProvider();
        var form=provider.GetRequiredService<MainForm>();
        if(args.Contains("--ui-smoke"))
        {
            try{form.VerifyEditor();MainForm.VerifyLanguageSwitch(()=>ActivatorUtilities.CreateInstance<MainForm>(provider));return 0;}
            catch(Exception ex){Console.Error.WriteLine(ex);File.WriteAllText("ui-error.txt",ex.ToString());return 1;}
        }
        var presenter=provider.GetRequiredService<InvoicePresenter>();
        form.Shown+=(_,_)=>presenter.Start();
        form.FormClosing+=(_,e)=>e.Cancel=!presenter.MayClose();
        using var session=MainForm.Session(form,preference,
            ()=>ActivatorUtilities.CreateInstance<MainForm>(provider),presenter);
        Application.Run(session);
        return 0;
    }
}
