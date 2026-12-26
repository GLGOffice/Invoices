# Google Stitch design request · GLGOffice Invoices for Android

Design a complete native Android app for Georgian office staff who check invoices, customer prices and stock while away from their desks. Produce a connected, high-fidelity prototype, reusable components and an annotated developer handoff. Begin with the populated invoice list and invoice detail. Then design the rest of the flows using the same visual language. Show working screens with realistic data, no marketing pages or device mockup frames.

## Non-negotiable product rules

- Android is a **read-only viewer**. No create, edit, unlock, upload, overwrite, delete, add product, price editing, stock reservation or drag handles. Windows remains the authoring app. A padlock and the Georgian label “მხოლოდ კითხვა” communicate this once per detail screen.
- **All source selection happens in Google Drive.** Never show a local file picker, Android DocumentsUI, filesystem paths, device storage, Downloads or an OAuth JSON file selection on mobile. Use the Google account/consent system surface and an in-app Drive browser backed by the Drive API. Do not design a fake Google password form.
- Sync downloads a folder's direct invoice XML documents, Clients.xml and Prices.xml. It replaces the device's previous offline snapshot only after a successful download and validation. It never changes Drive. A single invoice can also be opened directly from Drive without replacing the library. Inventory uses a separately selected read-only XLSX or XLSM file.
- The Contacts directory owns names, immutable client IDs, tax identifiers, address presets and contact presets. Invoices owns the separate last-price records, keyed by client ID and product. Preserve historical printed amounts even when a current price differs. Keep all identifiers as strings, including leading zeros.
- Georgian is the primary UI language. Prepare an English localization variant for the core flows. Keep “Google Drive”, “RS.ge”, “PDF”, “XML”, “2019” and “Compact” intact. Use GEL, dot decimals, day.month.year and 24-hour time. All data below is synthetic.

## Art direction

Imagine a well-maintained Windows business utility from 2009–2013 redesigned for touch. Keep the recognizable chrome, precise borders, text-and-icon commands, tab strips, compact lists, report tables and status bar. Use flat rectangular work areas, a subtle light-blue toolbar bevel, square corners or a 2 dp radius, 1 dp dividers and restrained selection highlighting. Avoid floating action buttons, giant rounded cards, pill navigation, glass, oversized blank headers, decorative illustration and emoji.

Use the original **FatCow Farm-Fresh** full-colour raster icons. Prefer existing assets from the GLGOffice Windows app. Use 16×16 and 32×32 sources at their intended proportions. Center a crisp 20–24 dp icon in a 48 dp target. Never stretch it. Pair every primary command with a short Georgian label. If exact art is unavailable, supply a labelled asset slot and map it to an intended FatCow file in the handoff. Keep the genuine Google Drive brand mark for the Drive entry. Include the FatCow attribution and CC BY 3.0 credit in About.

| Function | Icon direction | Georgian copy |
|---|---|---|
| Invoice library | blue document stack | ინვოისები |
| Client list | address book | კლიენტები |
| Sync | paired green arrows | სინქრონიზაცია |
| Open remote invoice | open yellow folder with XML sheet | XML გახსნა |
| Inventory | brown cartons | საწყობი |
| Last prices | price tag or coins | ბოლო ფასები |
| Taxpayer check | magnifier over ID | RS.ge |
| Print | printer with page | ბეჭდვა |
| PDF | white sheet with red PDF mark | PDF |
| Offline | unplugged network cable | ხაზგარეშე |
| Read only | brass padlock | მხოლოდ კითხვა |
| Warning | yellow triangle plus text | არასაკმარისი ნაშთი |
| Settings | gears | პარამეტრები |

Base the light UI on #F0F0F0 chrome, white work surfaces, #D5E4F2 selected rows, #8FAAC1 rules, #173958 header, #102334 text, #435871 secondary text, #006653 totals and #8B3900 warnings. Alternate rows white and #F2F6FA. Also provide a dark variant with #14191F canvas, #202932 panels, #344557 borders, #F2F6FB text and #9FCBFF selection accents. Preserve the icons' transparent edges. Use Noto Sans Georgian with Roboto or a metric-compatible fallback, 14–16 sp row labels, 13 sp metadata, 17–19 sp titles, tabular money and right-aligned decimals. Keep Georgian letters legible without forced capitalization. Show focus rings and a pressed state.

## Information architecture and screens

1. **First launch.** Title, small Drive icon, one sentence explaining read-only access, “Google Drive-თან დაკავშირება” and help. Show a separate returning-user state with the last successful sync, selected folder and offline library. Do not require sign-in to read an existing snapshot.
2. **Connection and account.** Use the system account chooser and consent handoff. Show waiting with a reachable Cancel action, permission denied, expired authorization, unavailable Google Play services and retry. Explain that the read permission covers Drive while the app downloads selected content. Sign-out confirms removal of the phone's copy and leaves cloud originals intact.
3. **Drive folder browser.** Show account, Drive breadcrumb, search, refresh, scrollable folder rows and persistent “ამ საქაღალდის არჩევა”. Include My Drive, shared locations, nested folders, same-name folders distinguished by parent or ID, loading, empty and inaccessible states. In single-file mode select only invoice XML or inventory XLSX/XLSM as appropriate. Hide sidecars in the invoice picker. Show the selected folder name, account and action clearly before proceeding.
4. **Sync confirmation and progress.** Confirm replacing the previous offline copy. Use a determinate progress bar when counts are known, filename, count, Cancel and a compact result list. Illustrate successful refresh, interrupted network, duplicate filenames, corrupt XML, missing client reference and size limit. Keep the last usable snapshot visible on failure, with a clear timestamp.
5. **Invoice list.** Slim title bar with Drive and sync actions, traditional tabs for invoices and clients, persistent search by invoice number, client name or tax ID. Each row has a document icon, number, date, right-aligned GEL total and a second line for the client. Show selected, focused, loading, empty and no-search-match states. Keep the last sync time in a thin status area. Make filter clearing and returning to the same scroll position explicit.
6. **Invoice detail.** Back, read-only indicator, number, date, supplier, client, address, phone, line items, included-VAT total, bank details and note. Show stock status beside the relevant row and a compact bottom total while scrolling. A detail action opens product code, name, unit, quantity, invoice price, current client price and subtotal. Offer selectable text and copy actions for phone, tax ID and account. Never conflate historical and current prices.
7. **Clients and presets.** Searchable list, client detail, default address and phone, additional named addresses and contacts, optional email and a distinct “ბოლო ფასები” tab. Show archived records distinctly where visible. A price row contains SKU, variant description, unit, GEL amount and last update. Display zero as 0.00 ₾, missing as “—”.
8. **RS.ge lookup.** Show the exact ID about to be sent and require an explicit tap. Include pending/cancel, returned legal name, mismatch, no result, invalid ID, rate limit and timeout. Display a result without applying it or writing to the directory. Do not infer VAT registration from a name response.
9. **Inventory.** Drive workbook selection, filename, load time, refresh, search and view-only product list. Show source table and row, unit and available quantity. A shared SKU can represent several products. Match on name and unit, keep variants separate, and show an unresolved state if several matches remain. Combine repeated demand for the same variant. Unknown inventory is different from zero. Show “ნაშთი 2 • მოთხოვნილია 3” and a warning icon for a shortage. Never suggest editing the legacy workbook.
10. **Print and PDF.** Preview 2019 and Compact themes with a page counter and zoom. 2019 follows a classic black-and-white invoice with the GLG logo joined to the supplier underline, grey invoice heading, bordered date/number, black column headers and boxed bank details. Compact places seller and buyer beside each other on paper. Reflow for phone reading. Use the Android system print handoff, including Save as PDF. Keep the invoice and Drive originals unchanged.
11. **Settings and About.** Account, sync folder, last refresh, inventory source, theme, language, accessibility options, build version, credits and sign-out. Separate implemented controls from proposed future features in the handoff.

## Sample data and layout checks

Use invoice № 26001, 26.12.2026, Demo Supply, თბილისი, სატესტო კლიენტი. Article 001, საქონელი 0, 2 ცალი × 3.25 ₾ = 6.50 ₾. Article 002, მეტალის ბურღი D2.0, 3 ცალი × 2.50 ₾ = 7.50 ₾. Display “ჯამი დღგ-ს ჩათვლით” and **14.00 ₾**. Include another catalog entry with article 001 and a different name. Use fictional identifiers and demo bank details only. Include a long Georgian company name, multidigit quantity, 50-line invoice, leading-zero SKU and absent phone.

Design primarily at 412 × 892 dp. Also show 360 × 800, 320 dp wide, landscape and a tablet split view. Respect status/navigation bars and keyboard insets. Allow wrapping at 200% font scale without hiding totals or clipping Georgian scripts. Minimum 48 × 48 dp interactive targets. Meet 4.5:1 text contrast, pair colour with labels, provide TalkBack descriptions, logical reading order, keyboard navigation, visible focus and announcements for sync progress and errors. Provide a reachable overflow menu for secondary commands.

## Deliverables

Return named screens and component variants, a token table, an icon-to-command manifest, concise Georgian copy with English equivalents, responsive rules and a clickable prototype. Connect these paths end to end.

- Sign in → choose Drive folder → sync → search → read invoice → print preview.
- Open Drive XML → inspect stock shortage → inspect duplicate variants → return to invoice.
- Clients → presets → last prices → RS.ge lookup → cancel or inspect result.
- Offline launch → read cached invoice → failed refresh → retry → sign out.

Annotate Android system-owned dialogs separately. Show where the prototype proposes features beyond today's app. Include a checklist confirming there are no source pickers for local storage, financial write actions, clipped labels or inaccessible icon-only commands.
