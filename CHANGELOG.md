# Changelog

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
