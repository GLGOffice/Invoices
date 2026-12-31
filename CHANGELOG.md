# Changelog

## 1.0.0-beta.12

- Use Local and Remote throughout sync conflict review in English and Georgian. Keep Google Drive on the add-on, account and folder controls.
- Keep the selected Google Drive folder paired with its local mirror when saving preferences fails. Block switching folders during sync.
- Preserve independent edits to clients, categories and prices. Stop conflicting saves before writing any directory records.
- Protect existing non-invoice XML, including legacy inventory. Coordinate invoice saves with sync and detect removed files.
- Keep the saved invoice active and offer a retry if updating client details or prices fails.
- Show fractional line amounts in the editor, register and both print themes. Sum the displayed payable invoice totals in the register.
- Warn when a combined stock request exceeds the numeric limit.

## 1.0.0-beta.11

- Preserve the optional V1 entity types and embedded logos introduced in Clients 1.0.0-beta.15. Update both apps on each machine.
- Transfer only referenced, content-addressed client logos alongside Clients.xml. Verify incoming PNG files before writing them.
- Show a compact image fingerprint and named entity types during conflict review. Leave skipped versions independent.

## 1.0.0-beta.10

- Review competing edits to invoices, clients, categories and prices before Google Drive sync writes any files. Inspect the changed fields and choose the local or Drive version, or skip the record.
- Preview the result in English or Georgian with per-row Undo, bulk actions, keyboard navigation and explicit upload and download counts.
- Recheck reviewed copies, back up originals outside the mirror and track last-synced values per directory record. Keep unrelated edits automatic and skipped conflicts pending.

## 1.0.0-beta.9

- Review all nine Revenue Service fields with **Check against RS.ge** (**Alt+R**). Choose **Use name** to update only the current invoice’s client name.
- Preserve read-only protection, the saved client’s metadata, prices, XML and PDF layouts. Handle empty responses and ignore late results.
- Centre command icons, captions and status indicators in both interface languages.

## 1.0.0-beta.8

- Switch between ქართული and English with the globe menu or **Alt+L**. Keep the active theme, unsaved rows and read-only protection.
- Press **Alt+G** on an editable invoice to search the public registry by name or ID and select an organization. **F3** still opens your saved clients and **Alt+R** looks up a name on RS.ge.
- Use pale pane headings, labeled status indicators, distinct FatCow command icons and compact toolbars. **F1** opens keyboard help and **F4** opens client prices.
- Keep the original PDF layouts and XML formats. Publish only the Windows package and checksums. Screenshots stay in separate seven-day Actions artifacts and generated PDF proofs stay on the runner.

## 1.0.0-beta.7

- Label the client lookup **სახელის ძიება RS.ge-ზე** (Find name on RS.ge). Press **Alt+R** to start or cancel. The client name still requires confirmation.
- Keep the VAT ID, lookup, serial button and toolbars accessible down to 720 × 500. Use a separate lookup row when needed in Compact. Separate Delete from the row movement buttons.
- Improve keyboard order, focus outlines and Windows high contrast colors. Place Previous before Next in the invoice register.
- Add Windows screenshots and layout checks. The print layouts and XML schemas are unchanged.

## 1.0.0-beta.6

- Press F8 to browse saved invoices or Ctrl+H for the current client's history. Search invoice numbers, client details and products. Filter by date, sort by column and inspect lines before opening.
- Start a fresh draft from a previous sale. Check its number, prices, seller and bank details before saving under a new filename. Existing invoices still open read-only.
- Use Ctrl+D to repeat selected rows. The product picker keeps checked rows across searches, including distinct variants with the same SKU.
- Add classic menus, a document status band, visible stock warnings and a client picker with address and contact presets.
- Include Windows screenshots and matching PDF samples. The invoice, client and price XML formats are unchanged.

## 1.0.0-beta.5

- Retire the Android app and its build pipeline. The release now contains Windows builds and screenshots only.
- Support Clients V1 hierarchies, primary contacts and the separate Clients.Categories.xml catalog in Drive synchronization. Upgrade all machines together.

## 1.0.0-beta.4

- Browse Google Drive for invoices and inventory workbooks directly on Android and Windows. Keep Android read-only.
- Keep client selection and pricing visible on Windows with F3 and F4 shortcuts.
- Publish current sample screenshots and an Android design brief. OAuth setup requires the preview certificate registered for this build.

## 1.0.0-beta.3

- Make Android read-only. Add offline Drive downloads, local XML, contact and price browsing, stock checks, RS lookup and system printing.
- Move Prices.xml to GLGOffice.Invoices.Pricing with automatic reading of legacy files. Upgrade all installations before syncing.
- Capture Windows and emulator screenshots and label controls for screen readers.
- Android preview signing is temporary. Configure the Android OAuth client for this build or use the system file picker.

## 1.0.0-beta.2

- Select optional V1 address and contact presets, manually edit the invoice and preview client names via RS.ge.
- Keep legacy Excel inventory read-only. Preserve duplicate SKUs and warn about shortages across invoice lines.
- Align the GLG mark with the header rule in both themes.
- Add a Georgian Android 8+ preview with manual entry, GEL totals and V1 XML export. The preview uses a temporary debug key and future builds may require reinstalling.

## 1.0.0-beta.1

- Add the 2019 and Compact invoice themes with shared editor, print and PDF coordinates.
- Register Excel, Google Drive and XML storage through dependency injection.
- Exchange Clients.xml and Prices.xml with the GLGOffice.Clients V1 library.
- Back up and migrate the earlier combined sidecar on first use.
- Add read-only opening, explicit edit approval, warehouse lookup, client-specific pricing, and two-way Drive sync.
- Ship Windows x64 builds with SHA-256 manifests.
