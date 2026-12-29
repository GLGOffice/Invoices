# GLGOffice Invoices 1.0.0-beta.7

Download **Invoices-screens** from the [Windows build](https://github.com/GLGOffice/Invoices/actions/workflows/build.yml) for the exact revision. GitHub Actions retains the screenshots for seven days.

Windows captures of the native WinForms controls. All the examples use fictional data. The register fixture has 17 invoices and one intentionally unreadable file to show the skipped-file indicator. See [design references and workflow decisions](Design.md).

Both A4 samples show invoice 26027 with the same three lines and ₾42.40 total as the editor.

[2019 PDF](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-2019.pdf) · [Compact PDF](https://github.com/GLGOffice/Invoices/releases/download/v1.0.0-beta.7/Invoices-Compact.pdf)

## Invoice register

Press F8 to browse the current workspace. Select an invoice to see its complete product list and total.

## Customer history

Ctrl+H filters the register to the current client. Clear the client checkbox to compare sales across the workspace.

## Product lookup

The selected invoice shows matching products in gold and keeps the other lines visible for context.

## No matches

An unsuccessful search clears the line preview and disables Open and New from copy.

## Minimum register size

Both dates are inclusive. A draggable horizontal divider allocates room to the invoice list or line preview.

## 2019 invoice

The classic Excel layout with the original six columns. A saved invoice opens read-only.

## Payment details

The 2019 sheet scrolled down to the bank, account and payment note. The document number and state stay visible.

## Compact invoice

The same example with side-by-side parties and a shorter payment block.

## Inline editing

Enter a quantity directly in the grid. Ctrl+D repeats the selected lines.

## Client name lookup

Tab from the client’s tax ID to the name lookup button. Alt+R starts a search. Accept the suggested name to apply it.

## Cancel a lookup

The search button changes to a cancel command in the same position. This test holds a simulated request open until Alt+R cancels it.

## 2019 at minimum size

The 720 × 500 editor keeps the lookup beside the ID. Reduced toolbar labels retain command names and shortcuts.

## Compact at minimum size

When the button and ID cannot fit side by side, the button moves to a separate row above the city.

## Enlarged lookup text

At minimum window size, the lookup uses 13-point text. The editor allocates a separate line for the button.

## Row actions at minimum size

The item toolbar separates the deletion command on the right from the ordering controls and the product picker.

## Stock warning

The row flag and highlighted quantity identify a shortage. The status link shows the details.

## Product selection

Check products across several searches, or select multiple rows with Ctrl or Shift.

## Checked products

Review only checked products before inserting them. Uncheck a row to remove it.

## Legacy SKU selection

Two products can have the same code. Select one by description, price and source row.

## Client and presets

Select a customer, delivery address and contact. Copied details can be edited on the invoice.
