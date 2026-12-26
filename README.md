# GLGOffice Invoices

Download a Windows x64 release and extract it. Run GLGOffice.Invoices.exe with the .NET 10 Desktop Runtime. A local workspace works offline. No Google credentials, customer records or bank account details ship with the public build.

## Create an invoice

1. Fill in the seller and bank details. Use the seller profile action to reuse the values for new invoices. Your existing local Profile.xml takes precedence over the generic public defaults.
2. Use the toolbar theme selector. **2019** follows the original Excel layout. **Compact** places both parties side by side and the notes beside the bank block. Changing themes preserves the document and read-only state. The preference is local to the workstation.
3. Enter a client or select a saved one with F3. F4 opens client prices. F2 searches the product catalog. Ctrl+Insert adds a manual row. Ctrl or Shift selects multiple products and invoice rows. The row toolbar moves and sorts the selection. Enter VAT-inclusive GEL prices.
4. Choose the folder containing your annual PDF subfolders. The number button suggests YY followed by the PDF count plus one, padded to three positions. This does not reserve a number across devices.
5. Ctrl+S saves XML. Ctrl+O reopens it read-only. Unlocking requires explicit approval. The PDF button writes A4 directly. Ctrl+P prints. See [Drive and pricing](DRIVE.md) for optional synchronization.

The Excel add-on reads Imported, Imported_Inactive, Berdia, Berdia_Inactive, Domestic, Domestic_Inactive and SpareParts tables, or one Products table. It uses the cached values of არტიკული, დასახელება, ერთეული and სარეალიზაციო ფასი or ერთეულის ფასი. Store SKUs as text for leading zeros.

## Development

    dotnet build GLGOffice.slnx -c Release
    dotnet run --project Checks -c Release -- sample.pdf
    dotnet publish Invoices/GLGOffice.Invoices -c Release -r win-x64 --self-contained false

The app uses MVP and compile-time dependency injection. The WinForms host owns the toolbar and field controls. Addons.Abstractions defines toolbar contributions and product access. Excel and GoogleDrive supply commands and behavior. Storage.Abstractions defines invoice persistence. Storage.Xml implements local XML and workspace reconciliation. Sync.Abstractions isolates remote folder operations from the Google transport. Core owns invoice types and the legacy migration reader. The independent GLGOffice.Clients V1 source snapshot under vendor is pinned for offline builds. See vendor/README.md.

Themes/InvoiceTheme.cs declares named paper slots in an 812-unit coordinate space. Both the editor and output engine consume the same keys and coordinates. Forms/Theme.cs positions the native controls and accounts for editor-only toolbar and scrolling space. Themes/InvoicePage.cs paginates immutable print snapshots. Add new layouts to InvoiceTheme.All and run the layout checks. Changing appearance requires no invoice schema changes.

Use Conventional Commits. Set Version in Directory.Build.props with a matching changelog section. The first successful main build for an alpha, beta or rc version publishes a prerelease. Push a matching vX.Y.Z tag for a stable release. Existing release assets are left untouched.

### Client details

Use Clients beta.3 or later to manage address and contact presets in the same directory. Choose a client and select the delivery address and contact. City, address and phone are copied into the invoice. The V1 invoice has no contact person or email field. Manual edits remain available after selection. Existing directory records are matched by tax ID or, if absent, name. Changing that identity can create a new client when saving. Click RS.ge beside the client ID to send that ID to the Revenue Service, then confirm the proposed name. Click × to cancel.

### Legacy inventory 0.1

Open an existing workbook via the Excel add-on. It is never created, saved or decremented. Refresh after the workbook changes. F2 shows the source table and row and keeps duplicate SKUs. Entering a shared code opens a variant chooser. For these codes prices are keyed by code, name and unit. Avoid renaming a variant on an invoice if you need it matched on reload. Identical variants without a unique match are flagged as ambiguous.

Stock checks use a cached quantity column (ნაშთი, ნაშთი საწყობში, რაოდენობა, ხელმისაწვდომი რაოდენობა, მიმდინარე ნაშთი, Stock or Available). A dash means unavailable. Quantities across rows of the same product are added together. Hover over the row warning for details. Confirm shortages before saving, exporting PDF or printing. Missing or uncached stock is not treated as zero.

### Price ownership

GLGOffice.Invoices.Pricing owns [Prices.v1.xsd](Storage.Xml/Prices.v1.xsd) and Prices.xml. Its V1 namespace is urn:glgoffice:invoices:prices:v1. The reader also accepts the earlier urn:glgoffice:clients:prices:v1. New writes use the new namespace. Upgrade both applications on all workstations before synchronizing. Back up both files first. The price editor is on the invoice toolbar. Price records use the client UUID, normalized product key and GEL. Saves merge by newest UTC timestamp and break ties by higher amount.

### Read-only Android preview

Use Android 8+ with Google Play services for Drive. Choose an invoice or workbook directly in Google Drive. Sync the folder containing Clients.xml and Prices.xml to browse the library and prices offline. System print offers Save as PDF. The mobile print layout is simplified. Open an existing Excel inventory from the Drive warehouse button for local stock checks. No invoice edits, uploads or stock writes are available.

For direct sync enable Drive API, configure consent for drive.readonly, register an Android OAuth client for ge.glgoffice.invoices.preview and the SHA-1 of the installed signing certificate (apksigner verify --print-certs). No client JSON is needed on Android. CI generates a temporary preview signing key. Reinstalling a later preview can require a new registration. For repeatable signing use the same local Android debug keystore. Build with JDK 17, SDK 36 and Gradle 8.11.1 via gradle -p Android assembleDebug.

Choose Google Drive, approve access, select the folder and confirm replacement. Repeat to refresh. The read-only permission covers the account's Drive. The app lists folders then downloads direct XML files of the chosen folder only. The last successful snapshot stays on the device until sign-out or replacement. Only one snapshot is kept. Downloads are capped at 16 MiB per XML and 32 MiB combined. Failed or cancelled refreshes preserve the previous snapshot. Sign-out clears local data and the current token when available. Revoke the Google grant in account settings if needed.

### Screenshots

The Windows smoke tests and Android emulator capture synthetic examples during each build.

<img src="https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.4/Android.png" width="315" alt="Android read-only invoice with two products and a GEL total">

![2019 Windows editor](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.4/Invoices-2019.png)
![Compact Windows editor](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.4/Invoices-Compact.png)

[Android design brief for Google Stitch](Android/STITCH.md)
