# Changelog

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
