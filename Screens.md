# GLGOffice Invoices 1.0.0-beta.7

Windows captures of the native WinForms controls. All the examples use fictional data. The register fixture has 17 invoices and one intentionally unreadable file to show the skipped-file indicator. See [design references and workflow decisions](Design.md).

Both A4 samples show invoice 26027 with the same three lines and ₾42.40 total as the editor.

[2019 PDF](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-2019.pdf) · [Compact PDF](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Compact.pdf)

## Invoice register

Press F8 to browse the current workspace. Select an invoice to see its complete product list and total.

[![Invoice register](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Register.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Register.png)

## Customer history

Ctrl+H filters the register to the current client. Clear the client checkbox to compare sales across the workspace.

[![Customer history](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-History.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-History.png)

## Product lookup

The selected invoice shows matching products in gold and keeps the other lines visible for context.

[![Product lookup](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Search.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Search.png)

## No matches

An unsuccessful search clears the line preview and disables Open and New from copy.

[![No matches](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Empty.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Empty.png)

## Minimum register size

Both dates are inclusive. A draggable horizontal divider allocates room to the invoice list or line preview.

[![Minimum register size](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Small.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Small.png)

## 2019 invoice

The classic Excel layout with the original six columns. A saved invoice opens read-only.

[![2019 invoice](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-2019.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-2019.png)

## Payment details

The 2019 sheet scrolled down to the bank, account and payment note. The document number and state stay visible.

[![Payment details](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Payment.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Payment.png)

## Compact invoice

The same example with side-by-side parties and a shorter payment block.

[![Compact invoice](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Compact.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Compact.png)

## Inline editing

Enter a quantity directly in the grid. Ctrl+D repeats the selected lines.

[![Inline editing](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Editing.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Editing.png)

## Client name lookup

Tab from the client’s tax ID to the name lookup button. Alt+R starts a search. Accept the suggested name to apply it.

[![Client name lookup](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-CompactLookup.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-CompactLookup.png)

## Cancel a lookup

The search button changes to a cancel command in the same position. This test holds a simulated request open until Alt+R cancels it.

[![Cancel a lookup](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-LookupCancel.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-LookupCancel.png)

## 2019 at minimum size

The 720 × 500 editor keeps the lookup beside the ID. Reduced toolbar labels retain command names and shortcuts.

[![2019 at minimum size](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Narrow2019.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Narrow2019.png)

## Compact at minimum size

When the button and ID cannot fit side by side, the button moves to a separate row above the city.

[![Compact at minimum size](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-NarrowCompact.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-NarrowCompact.png)

## Enlarged lookup text

At minimum window size, the lookup uses 13-point text. The editor allocates a separate line for the button.

[![Enlarged lookup text](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-LargeLookup.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-LargeLookup.png)

## Row actions at minimum size

The item toolbar separates the deletion command on the right from the ordering controls and the product picker.

[![Row actions at minimum size](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-NarrowItems.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-NarrowItems.png)

## Stock warning

The row flag and highlighted quantity identify a shortage. The status link shows the details.

[![Stock warning](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Stock.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Stock.png)

## Product selection

Check products across several searches, or select multiple rows with Ctrl or Shift.

[![Product selection](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Products.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Products.png)

## Checked products

Review only checked products before inserting them. Uncheck a row to remove it.

[![Checked products](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Marked.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Marked.png)

## Legacy SKU selection

Two products can have the same code. Select one by description, price and source row.

[![Legacy SKU selection](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Variants.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Variants.png)

## Client and presets

Select a customer, delivery address and contact. Copied details can be edited on the invoice.

[![Client and presets](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Clients.png)](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Clients.png)
