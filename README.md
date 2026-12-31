# GLGOffice Invoices

Download a Windows x64 release and extract it. Run GLGOffice.Invoices.exe with the .NET 10 Desktop Runtime. A local workspace works offline. No Google credentials, customer records or bank account details ship with the public build.

Press **F1** for the keyboard guide. The header shows the current number, date, client and editing state. You can always read the state in text beside the colored dot.

Use the globe menu or **Alt+L** to switch between **ქართული** and **English**. Georgian is the default. Each application remembers its own preference on this computer. Switching languages preserves the current draft, including unsaved fields. User data and XML values stay as entered. Windows supplies the language of system dialogs. The printed invoice and PDFs keep the selected theme’s original text and layout.

Use Clients 1.0.0-beta.15 with Invoices 1.0.0-beta.11 or later on all machines for V1 entity types and logos. Sync from Invoices after saving the directory. Client logos stay in the directory and do not change the invoice seller artwork.

## Windows requirements

Install the **x64 [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)**. The ZIP is framework-dependent. Use a serviced Windows 11 release for new installations. For older PCs, [Microsoft lists](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md) Windows 10 Enterprise 1607, 1809 and 21H2. Check the exact edition and lifecycle. [2016 LTSB](https://learn.microsoft.com/lifecycle/products/windows-10-2016-ltsb) requires ESU after October 2026. [LTSC 2019](https://learn.microsoft.com/lifecycle/products/windows-10-enterprise-ltsc-2019) has extended support through 9 January 2029.

The SDK's Windows 7.0 API target does not certify Windows 7 or 8.1. CI tests the current Windows runner. Test printing, fonts, display scaling and online services on the actual deployment image before rollout.

## Totals and concurrent edits

The invoice total sums the exact decimal products and rounds once to two places. A half-tetri line appears as 0.005 GEL. The register sums each invoice’s payable amount. Saving over a changed or deleted file requires a new name. Copy any conflicting price edits before reopening the editor. If only the client or price update fails, the invoice is already saved. Save again to retry the update.

## Create an invoice

1. Fill in the seller and bank details. Use the seller profile action to reuse the values for new invoices. Your existing local Profile.xml takes precedence over the generic public defaults.
2. Use the toolbar theme selector. **2019** follows the original Excel layout. **Compact** places both parties side by side and the notes beside the bank block. Changing themes preserves the document and read-only state. The preference is local to the workstation.
3. Enter a client or select a saved one with F3. F4 opens client prices. F2 searches the product catalog. Ctrl+Insert adds a manual row. Ctrl or Shift selects multiple products and invoice rows. The row toolbar moves and sorts the selection. Enter VAT-inclusive GEL prices.
4. Choose the folder containing your annual PDF subfolders. The number button suggests YY followed by the PDF count plus one, padded to three positions. This does not reserve a number across devices.
5. Ctrl+S saves XML. Ctrl+O reopens it read-only. Unlocking requires explicit approval. The PDF button writes A4 directly. Ctrl+P prints. See [Drive and pricing](DRIVE.md) for optional synchronization and conflict review.

The Excel add-on reads Imported, Imported_Inactive, Berdia, Berdia_Inactive, Domestic, Domestic_Inactive and SpareParts tables, or one Products table. It uses the cached values of არტიკული, დასახელება, ერთეული and სარეალიზაციო ფასი or ერთეულის ფასი. Store SKUs as text for leading zeros.

## Development

    dotnet build GLGOffice.slnx -c Release
    dotnet run --project Checks -c Release -- sample.pdf
    dotnet publish Invoices/GLGOffice.Invoices -c Release -r win-x64 --self-contained false

The app uses MVP and compile-time dependency injection. The WinForms host owns the toolbar and field controls. Addons.Abstractions defines toolbar contributions and product access. Excel and GoogleDrive supply commands and behavior. Storage.Abstractions defines invoice persistence. Storage.Xml implements local XML and workspace reconciliation. Sync.Abstractions isolates remote folder operations from the Google transport. Core owns invoice types and the legacy migration reader. The independent GLGOffice.Clients V1 source snapshot under vendor is pinned for offline builds. See vendor/README.md.

Themes/InvoiceTheme.cs declares named paper slots in an 812-unit coordinate space. Both the editor and output engine consume the same keys and coordinates. Forms/Theme.cs positions the native controls and accounts for editor-only toolbar and scrolling space. Themes/InvoicePage.cs paginates immutable print snapshots. Add new layouts to InvoiceTheme.All and run the layout checks. Changing appearance requires no invoice schema changes.

Use Conventional Commits. Set Version in Directory.Build.props with a matching changelog section. The first successful main build for an alpha, beta or rc version publishes a prerelease. Push a matching vX.Y.Z tag for a stable release. Existing release assets are left untouched.

### Client details

Use the current Clients app to manage address and contact presets in the same directory. Choose a client and select the delivery address and contact. City, address and phone are copied into the invoice. The V1 invoice has no contact person or email field. Manual edits remain available after selection. Existing directory records are matched by tax ID or, if absent, name. Changing that identity can create a new client when saving.

Use **Invoice → Search registry** or **Alt+G** in an editable invoice. Search the [Georgian public registry](https://enreg.reestri.gov.ge/main.php?m=new_index) by registered name or complete ID. Review the legal form and status. Select a row and press **Enter** to fill the client name and tax ID. Review the delivery details and prices if changing clients. Existing invoices require explicit unlocking first. Use **F3** for your saved directory.

**Check against RS.ge** (**შედარება RS.ge-სთან**) sends the client’s 9- or 11-digit tax ID to the Revenue Service. Press **Alt+R** on an editable invoice or Tab from the tax ID to the button and press Space. Press **Alt+R** again to cancel the request. Review all nine values and choose **Use name** to apply the registered name to this invoice. **Esc** keeps the original name. For longer results, use **Page Up**, **Page Down**, **Home** or **End** to scroll. The other fields are for reference. Use the Clients app to import metadata. A lookup does not verify the invoice or change prices, VAT calculations or the printed layout.

The lookup button stays beside the ID or moves to its own row when space is limited. Tab continues to the city. The number generator follows the invoice number in the Tab order.

### Legacy inventory 0.1

Open an existing workbook via the Excel add-on. It is never created, saved or decremented. Refresh after the workbook changes. F2 shows the source table and row and keeps duplicate SKUs. Entering a shared code opens a variant chooser. For these codes prices are keyed by code, name and unit. Avoid renaming a variant on an invoice if you need it matched on reload. Identical variants without a unique match are flagged as ambiguous.

Stock checks use a cached quantity column (ნაშთი, ნაშთი საწყობში, რაოდენობა, ხელმისაწვდომი რაოდენობა, მიმდინარე ნაშთი, Stock or Available). A dash means unavailable. Quantities across rows of the same product are added together. Hover over the row warning for details. Confirm shortages before saving, exporting PDF or printing. Missing or uncached stock is not treated as zero.

### Price ownership

GLGOffice.Invoices.Pricing owns [Prices.v1.xsd](Storage.Xml/Prices.v1.xsd) and Prices.xml. Its V1 namespace is urn:glgoffice:invoices:prices:v1. The reader also accepts the earlier urn:glgoffice:clients:prices:v1. New writes use the new namespace. Upgrade both applications on all workstations before synchronizing. Back up both files first. The price editor is on the invoice toolbar. Price records use the client UUID, normalized product key and GEL. Local saves merge by newest UTC timestamp and break ties by higher amount. During Drive sync you decide which competing edit to keep.

### Finding and reusing invoices

**F8** lists the invoice XML files directly in the current workspace. For Google Drive this is the last synchronized mirror. Sync or change folders in the Drive window. Files opened elsewhere via Ctrl+O remain outside the register. The skipped-file link reports unreadable files. The status bar shows the sum of the filtered invoices, including VAT.

**Ctrl+H** opens the same register for the invoice's client. Search by number, client, tax ID, filename, product or SKU. Tick either calendar to constrain the period. Click a heading to sort. Use **Ctrl+F** for search, **F6** to switch tables and **Esc** to return to your draft.

**Enter** opens a saved document read-only. **Ctrl+D** in the register starts a new invoice with today's date and an empty number. Check the copied seller, bank, client and historic prices. The first save needs an unused filename. In the editor, **Ctrl+D** duplicates the selected item rows. **F2** keeps checked products across searches. Use Space to check a product, then review only checked products before adding them. With no boxes checked, the picker uses the selected rows.

### Windows checks

The [Windows workflow](https://github.com/GLGOffice/Invoices/actions/workflows/build.yml) checks both languages and invoice themes before publishing. **Invoices-screens** is a separate seven-day build artifact containing `ka` and `en` captures of fictional data. The generated PDF proofs stay on the build runner. Releases contain the Windows package and its checksums.

See the [desktop design notes](Design.md) for the toolbar and register layout.
