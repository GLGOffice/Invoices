using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;
using GLGOffice.Invoices.Presentation;

sealed class TestView : IInvoiceView
{
    public event Action<Command> Requested = delegate
    {
    };
    public event Action Changed = delegate
    {
    };
    public InvoiceType Bill = new();
    public string Target = "";
    public string? LastError;
    public string Folder="";
    public void DirectoryPath(string path)=>Folder=path;
    public PartyType CurrentClient()=>Bill.Client;
    public RegisterPick? Choice;
    public RegisterPick? Browse(RegisterPresenter model)=>Choice;
    public string? ActiveFile;
    public bool Dirty;
    public void Send(Command command) => Requested(command);
    public void Modify() => Changed();
    public InvoiceType ReadInvoice() => Bill;
    public void Display(InvoiceType bill) => Bill = bill;
    public void Rows(List<ItemType> items, int[] selection, bool edit = false)
    {
        Bill.Items = items;
        Selection = selection;
    }

    public void RemoveRows(int[] indices)
    {
        foreach (int i in indices.OrderDescending())
            Bill.Items.RemoveAt(i);
    }

    public void MarkSort(bool ascending)
    {
    }

    public int[] Selection { get; set; } = [];
    public int SortColumn => 1;
    public DateTime Day => Bill.Date;
    public string Number { set => Bill.Number = value; }

    public bool Answer=true; public bool Locked; public void Lock(bool value)=>Locked=value; public bool Confirm(string question) => Answer;
    public string? Choose(Command command, string suggestion) => command == Command.Source ? Path.Combine(AppContext.BaseDirectory, "fixture.xlsx") : Target;
    public Product[] Pick(IEnumerable<Product> catalog) => catalog.Take(3).ToArray();
    public void Status(string? file, bool dirty, string? source, int count, string? folder) { ActiveFile=file;Dirty=dirty; }
    public void Error(string message) => LastError = message;
    public void Print(InvoiceType bill, bool preview)
    {
    }

    public void Lookup(Func<string, Product?> find)
    {
    }
}
