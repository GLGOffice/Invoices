using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Presentation;
public enum Command
{
    EditInvoice, Clients, Prices, Cloud, Pdf,
    New,
    Open,
    Save,
    SaveAs,
    Profile,
    Preview,
    Print,
    Source,
    Refresh,
    Folder,
    Serial,
    Add,
    Pick,
    Top,
    Up,
    Down,
    Bottom,
    Delete,
    Asc,
    Desc,
    Register, CustomerHistory, DuplicateRows
}

public interface IInvoiceView
{
    event Action<Command> Requested;
    event Action Changed;
    InvoiceType ReadInvoice();
    void Display(InvoiceType bill);
    void Lock(bool value) {}
    void DirectoryPath(string path) {}
    RegisterPick? Browse(RegisterPresenter presenter)=>null;
    void FocusNumber() {}
    PartyType CurrentClient()=>new();
    void EditPrices(Workspace store) {}
    void ChooseClient(List<Customer> clients) {}
    void Manage(Workspace store) {}
    void ExportPdf(InvoiceType invoice) {}
    void RemoveRows(int[] indices);
    void MarkSort(bool ascending);
    void Rows(List<ItemType> items, int[] selection, bool edit = false);
    int[] Selection { get; }

    int SortColumn { get; }

    DateTime Day { get; }

    string Number { set; }

    bool Confirm(string question);
    string? Choose(Command command, string suggestion);
    Product? ChooseVariant(IEnumerable<Product> matches)=>null;
    Product[] Pick(IEnumerable<Product> catalog);
    void Status(string? file, bool dirty, string? source, int count, string? folder);
    void Error(string message);
    void Print(InvoiceType bill, bool preview);
    void StockChanged(StockIndex index) {}
    void Lookup(Func<string, Product?> find);
}

public sealed class InvoicePresenter
{
    static bool English=>System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en";
    IInvoiceView view;
    readonly IInvoiceStorage documents;
    readonly IProductCatalog products;
    readonly string settings, profile;
    Paths paths = new();
    string? filename;
    bool dirty,locked,copyDraft;
    readonly Workspace store;
    string? loadedHash;
    string LibraryPath=>Path.Combine(Path.GetDirectoryName(settings)!,"Library.xml");
    IReadOnlyList<Product> catalog = [];
    public InvoicePresenter(IInvoiceView view, string home,IInvoiceStorage documents,IProductCatalog products)
    {
        this.view = view;this.documents=documents;this.products=products;
        store=new(home);
        settings = Path.Combine(home, "Paths.xml");
        profile = Path.Combine(home, "Profile.xml");
        Bind();
    }

    // Swapping the localized view must preserve document revision, copy protection,
    // the active Drive workspace and the unsaved state of this presenter.
    public void Attach(IInvoiceView next)
    {
        ArgumentNullException.ThrowIfNull(next);
        if (ReferenceEquals(next, view)) return;
        view.Requested -= Run;
        view.Changed -= OnChanged;
        view = next;
        Bind();
    }

    void OnChanged()
    {
        if (dirty) return;
        dirty = true;
        Update();
    }

    void Bind()
    {
        view.Requested += Run;
        view.Changed += OnChanged;
        view.Lookup(code => {
            var matches=store.Stock.Matches(code);
            if(matches.Length==0)return null;
            if(matches.Length==1)return store.Priced(matches[0],view.CurrentClient());
            return view.ChooseVariant(store.PricedCatalog(matches,view.CurrentClient()));
        });
    }

    public void Start()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(settings)!);
            store.Select();
            if(File.Exists(LibraryPath)){
                var selected=Documents.Load<Library>(LibraryPath);
                store.Select(selected.Account,selected.Folder);
            }
            if (File.Exists(settings))
                paths = Documents.Load<Paths>(settings);
        }
        catch (Exception e)
        {
            view.Error(e.GetBaseException().Message);
        }

        view.DirectoryPath(store.Cache);
        Run(Command.New);
        if (!string.IsNullOrEmpty(paths.Catalog))
            Run(Command.Refresh);
    }

    void Update() => view.Status(filename, dirty, store.DriveCatalogName??paths.Catalog, catalog.Count, paths.PdfRoot);
    public bool MayClose() => !dirty || view.Confirm((English ? "Discard unsaved changes?" : "გაუქმდეს შეუნახავი ცვლილებები?"));
    void Show(InvoiceType bill, string? file)
    {
        var hash=file==null?null:Workspace.Hash(File.ReadAllBytes(file));
        view.Display(bill);
        loadedHash=hash;
        copyDraft=false;
        locked=file!=null;
        view.Lock(locked);
        filename = file;
        dirty = false;
    }

    void OpenInvoice(string path)
    {
        // Keep the original stable until both parsing and hashing finish.
        using var read=File.OpenRead(path);
        Show(documents.Open(path),path);
    }

    void SaveInvoice(string target,InvoiceType bill)
    {
        if(!target.EndsWith(".xml",StringComparison.OrdinalIgnoreCase))throw new IOException("XML only");
        string name=Path.GetFileName(target);
        if(Workspace.Reserved(name))throw new IOException(name+(English ? " — Protected file" : " — დაცული ფაილი"));
        using(Workspace.InvoiceWriter(target))
        {
            bool exists=File.Exists(target);
            if(copyDraft&&exists)
                throw new IOException(English ? "Choose a new file name for the copy." : "ასლისთვის აირჩიეთ ახალი ფაილის სახელი.");
            if(string.Equals(target,filename,StringComparison.OrdinalIgnoreCase))
            {
                if(!exists||Workspace.Hash(File.ReadAllBytes(target))!=loadedHash)
                    throw new IOException(English ? "The file changed or was deleted. Save under another name." : "ფაილი შეიცვალა ან წაიშალა. შეინახეთ სხვა სახელით.");
            }
            else if(exists)
            {
                // Save As may replace only an invoice the storage provider can open.
                try { _=documents.Open(target); }
                catch(Exception e) when(e is InvalidDataException or System.Xml.XmlException or System.Xml.Schema.XmlSchemaException or InvalidOperationException)
                {
                    throw new IOException(English ? "Cannot replace this file. Choose a new invoice name." : "ამ ფაილის ჩანაცვლება შეუძლებელია. აირჩიეთ ინვოისის ახალი სახელი.");
                }
            }
            if(exists)documents.Save(target,bill);
            else documents.Create(target,bill);
            filename=target;
            copyDraft=false;
            dirty=false;
            loadedHash=null;
            loadedHash=Workspace.Hash(File.ReadAllBytes(target));
        }
        try { store.Remember(bill); }
        catch(Exception ex)
        {
            view.Error((English
                ? "Invoice saved. Clients.xml or Prices.xml could not be updated. Save again to retry."
                : "ინვოისი შენახულია. Clients.xml ან Prices.xml ვერ განახლდა. ხელახლა სცადეთ შენახვა.")
                +Environment.NewLine+ex.GetBaseException().Message);
        }
    }

    void Browse(bool history)
    {
        var choice=view.Browse(new RegisterPresenter(store.Cache,view.CurrentClient(),history,filename));
        if(choice==null)return;
        var entry=choice.Entry;
        using var source=new FileStream(entry.Path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(source))!=entry.Revision)
            throw new IOException((English ? "The invoice changed. Reopen the register." : "ინვოისი შეიცვალა. ხელახლა გახსენით ჟურნალი."));
        var invoice=documents.Open(entry.Path);
        if(!MayClose())return;
        if(!choice.Copy){Show(invoice,entry.Path);return;}
        invoice.Date=DateTime.Today;
        invoice.Number="";
        Show(invoice,null);
        copyDraft=true;
        dirty=true;
        view.FocusNumber();
    }

    void NewInvoice()
    {
        using var stream = Documents.Asset("Assets.Defaults.xml");
        var p = Documents.Read<Profile>(stream);
        if (File.Exists(profile))
        {
            try
            {
                p = Documents.Load<Profile>(profile);
            }
            catch (Exception ex)
            {
                view.Error(ex.GetBaseException().Message);
            }
        }

        var b = new InvoiceType
        {
            Supplier = p.Supplier,
            BankDetails = p.BankDetails,
            Note = p.Note
        };
        if (Directory.Exists(paths.PdfRoot))
            b.Number = Documents.Serial(paths.PdfRoot, b.Date);
        Show(b, null);
    }

    bool Folder()
    {
        if (view.Choose(Command.Folder, paths.PdfRoot ?? "")is not string root)
            return false;
        paths.PdfRoot = root;
        Documents.Write(settings, paths);
        return true;
    }

    bool AcceptStock(InvoiceType bill)
    {
        var warnings=store.Stock.Warnings(bill.Items).Values.Distinct().ToList();
        return warnings.Count==0||view.Confirm(string.Join(Environment.NewLine,warnings.Take(8))+(English ? "\nContinue?" : "\nგავაგრძელოთ?"));
    }

    void Run(Command c)
    {
        try
        {
            if(locked && c is not (Command.Register or Command.CustomerHistory or Command.Open or Command.New or Command.Print or Command.Preview or Command.Pdf or Command.Cloud or Command.Source or Command.Refresh or Command.Folder or Command.EditInvoice))return;
            switch (c)
            {
                case Command.Register:
                case Command.CustomerHistory:
                    Browse(c==Command.CustomerHistory);
                    break;
                case Command.EditInvoice:
                    if(locked && view.Confirm((English ? "This invoice is protected. Allow editing?" : "ინვოისი დაცულია. ნამდვილად გსურთ რედაქტირება?")))
                    { locked=false;view.Lock(false); }
                    break;
                case Command.Prices:view.EditPrices(store);break;
                case Command.Clients:store.Reload();view.ChooseClient(store.Book.Clients);break;
                case Command.Pdf:
                    var pdf=view.ReadInvoice();Documents.Check(pdf);if(AcceptStock(pdf))view.ExportPdf(pdf);break;
                case Command.Cloud:
                    if(dirty){view.Error((English ? "Save your changes first." : "ჯერ შეინახეთ ცვლილებები."));break;}
                    var prior=store.Cache;
                    store.DriveInvoice=null;
                    store.DriveProducts=null;
                    view.Manage(store);
                    view.DirectoryPath(store.Cache);
                    if(prior!=store.Cache){
                        catalog=[];store.Stock=new([]);store.DriveCatalogName=null;paths.Catalog=null;
                        view.StockChanged(store.Stock);
                    }
                    if(store.DriveProducts is { } loaded){
                        catalog=loaded;store.Stock=new(catalog);view.StockChanged(store.Stock);
                    }
                    if(store.DriveInvoice is string chosen)OpenInvoice(chosen);
                    else if(prior!=store.Cache)NewInvoice();
                    else if(filename!=null && File.Exists(filename)&&Workspace.Hash(File.ReadAllBytes(filename))!=loadedHash)
                        OpenInvoice(filename);
                    break;
                case Command.New:
                    if (MayClose())
                        NewInvoice();
                    break;
                case Command.Open:
                    if (view.Choose(c, "")is string file && MayClose())
                        OpenInvoice(file);
                    break;
                case Command.Save:
                case Command.SaveAs:
                    var bill = view.ReadInvoice();
                    Documents.Check(bill);
                    if(!AcceptStock(bill))break;
                    string? target = c == Command.Save ? filename : null;
                    target ??= view.Choose(Command.SaveAs, "Invoice-" + string.Concat(bill.Number.Where(char.IsLetterOrDigit)) + ".xml");
                    if (target != null)
                    {
                        SaveInvoice(target,bill);
                    }

                    break;
                case Command.Profile:
                    if (view.Confirm((English ? "Use this seller, bank and note on new invoices?" : "შენახული გამყიდველი, ბანკი და შენიშვნა გამოიყენოთ ახალ ინვოისებში?")))
                    {
                        var b = view.ReadInvoice();
                        Documents.Write(profile, new Profile { Supplier = b.Supplier, BankDetails = b.BankDetails, Note = b.Note });
                    }

                    break;
                case Command.Preview:
                case Command.Print:
                    var invoice = view.ReadInvoice();
                    Documents.Check(invoice);
                    if(c==Command.Print&&!AcceptStock(invoice))break;
                    view.Print(invoice, c == Command.Preview);
                    break;
                case Command.Source:
                case Command.Refresh:
                    if(store.DriveCatalogName!=null&&c==Command.Refresh){Run(Command.Cloud);break;}
                    var src = c == Command.Source ? null : paths.Catalog;
                    src ??= view.Choose(Command.Source, "");
                    if (src == null)
                        break;
                    catalog = products.Load(src).ToList();
                    store.Stock=new(catalog);
                    view.StockChanged(store.Stock);
                    store.DriveCatalogName=null;paths.Catalog = src;
                    Documents.Write(settings, paths);
                    break;
                case Command.Folder:
                    Folder();
                    break;
                case Command.Serial:
                    if (Directory.Exists(paths.PdfRoot) || Folder())
                        view.Number = Documents.Serial(paths.PdfRoot!, view.Day);
                    break;
                default:
                    Edit(c);
                    break;
            }
        }
        catch (Exception e)
        {
            view.Error(e.GetBaseException().Message);
        }
        finally
        {
            Update();
        }
    }

    void Edit(Command c)
    {
        var indices = view.Selection;
        if (c == Command.Delete)
        {
            if (indices.Length > 0 && view.Confirm((English ? $"Delete {indices.Length} selected row(s)?" : $"წაიშალოს {indices.Length} სტრიქონი?")))
            {
                view.RemoveRows(indices);
                dirty = true;
            }

            return;
        }

        var items = view.ReadInvoice().Items;
        if(c==Command.DuplicateRows)
        {
            if(indices.Length==0)return;
            var copies=indices.Order().Select(i=>items[i]).Select(i=>new ItemType{
                Article=i.Article,Name=i.Name,Unit=i.Unit,Quantity=i.Quantity,UnitPrice=i.UnitPrice
            }).ToArray();
            int first=indices.Max()+1;
            items.InsertRange(first,copies);
            indices=Enumerable.Range(first,copies.Length).ToArray();
        }
        else if (c is Command.Add or Command.Pick)
        {
            int start = items.Count;
            if (c == Command.Add)
                items.Add(new() { Quantity = 1 });
            else
            {
                if (catalog.Count == 0)
                    Run(Command.Source);
                if (catalog.Count == 0)
                    return;
                foreach (var p in view.Pick(store.PricedCatalog(catalog,view.CurrentClient())))
                    items.Add(new() { Article = p.Code, Name = p.Name, Unit = p.Unit, UnitPrice = p.Price, Quantity = 1 });
            }

            if (items.Count == start)
                return;
            indices = Enumerable.Range(start, items.Count - start).ToArray();
        }
        else
        {
            indices = Reorder(items, indices, c, view.SortColumn);
        }

        view.Rows(items, indices, c == Command.Add);
        if (c is Command.Asc or Command.Desc)
            view.MarkSort(c == Command.Asc);
        dirty = true;
    }

    public static int[] Reorder(List<ItemType> rows, int[] indices, Command c, int column)
    {
        var selected = indices.Select(i => rows[i]).ToHashSet();
        bool Mark(ItemType i) => selected.Contains(i);
        IEnumerable<ItemType> ordered = rows;
        switch (c)
        {
            case Command.Delete:
                rows.RemoveAll(Mark);
                break;
            case Command.Top:
                ordered = rows.OrderByDescending(Mark);
                break;
            case Command.Bottom:
                ordered = rows.OrderBy(Mark);
                break;
            case Command.Up:
            case Command.Down:
                int delta = c == Command.Up ? -1 : 1;
                foreach (int i in delta < 0 ? indices.Order() : indices.OrderDescending())
                {
                    int j = i + delta;
                    if (j >= 0 && j < rows.Count && !Mark(rows[j]))
                        (rows[i], rows[j]) = (rows[j], rows[i]);
                }

                break;
            case Command.Asc:
            case Command.Desc:
                object Key(ItemType i) => column switch
                {
                    0 => i.Article ?? "",
                    1 => i.Name,
                    2 => i.Unit ?? "",
                    3 => i.Quantity,
                    4 => i.UnitPrice,
                    _ => i.Quantity * i.UnitPrice
                };
                ordered = c == Command.Asc ? rows.OrderBy(Key) : rows.OrderByDescending(Key);
                break;
        }

        var result = ordered.ToList();
        rows.Clear();
        rows.AddRange(result);
        return Enumerable.Range(0, rows.Count).Where(i => Mark(rows[i])).ToArray();
    }
}
