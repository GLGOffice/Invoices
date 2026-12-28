# Desktop invoicing workflows

## Two questions an operator asks

**What did we sell this customer last time?** Press **Ctrl+H** on an invoice. Select a previous sale and inspect its lines. The draft stays on screen behind the register. Closing the register returns to that draft. Choosing **Open** or **New from copy** first asks about any unsaved work.

**Which part was on that invoice?** Open the full register with **F8**. Enter a partial SKU or product name. The upper table lists matching documents once each. The lower table shows every line of the selected invoice and highlights matches. An invoice for three different drill bits can be identified by its description and unit even when their codes coincide.

## What informed the design

These references come from period manuals, application screenshots and release notes. The [Windows captures](Screens.md) show the resulting WinForms interface with fictional data.

| Desktop reference | Observed interaction | Decision in GLGOffice |
| --- | --- | --- |
| [QuickBooks 2011, lesson 6, printed p. 166](https://http-download.intuit.com/http.intuit/CMO/accountant/training/iep/2011/resources/2011_qbic_Instructors_res_guide.pdf#page=174) | Recent transactions sit beside the invoice. The operator can collapse the history and step through documents. | A history command on the invoice opens the register for its client. The separate window keeps the 2019 sheet wide enough for six columns on a small display. |
| [MYOB AccountRight v19, Sales Register](https://www.acoba.com.au/wp-content/uploads/2020/01/MYOB-UserGuide-V19.pdf#page=154) | The register combines a customer filter, date interval, sortable transaction list and access to the underlying sale. | Two optional inclusive dates, an active-client checkbox and a result total make it possible to compare orders. Invoice V1 has no payment ledger, so the total is the face value of matching invoices. |
| [Sage Peachtree 2009–2012 feature overview](https://www.computerizedbusiness.com/images/top%20feature%20overview%202009_2012.pdf#page=1) and [Sales/Invoicing window](https://www.teachucomp.com/samples/peachtree/manuals/Peachtree-Introductory.pdf#page=43) | A saved sale can become a new transaction. The entry screen keeps its list, print and save commands visible. | A copy has today's date, an empty number and no saved path. The first save requires a new file. The operator can review the historic prices, seller and bank details before saving. |
| [GnuCash 2.6 release tour](https://www.gnucash.org/2.6-release-tour.phtml) and [invoice editor](https://code.gnucash.org/website/docs/v2.6/C/gnucash-guide.pdf#page=212) | Duplication is available in transaction search results and in the line editor. | Ctrl+D in the register starts one draft. Ctrl+D in the item grid duplicates selected rows in document order. Quantity warnings recalculate after insertion. |
| [Microsoft Dynamics GP, Sales Order Processing, Quantity shortage indicators](https://download.microsoft.com/download/7/8/2/782D9500-22CD-4279-A2BA-0B4239688C19/SalesOrderProcessing.pdf) | The quantity field marks shortages and provides an action for more detail. | The quantity cell and row flag point to the issue. A status link locates the first affected row. Legacy stock is read-only and a missing balance remains unknown. |
| [QuickBooks 2011 Reviewer’s Guide, Add Multiple Items](https://http-download.intuit.com/http.intuit/CMO/intuit/press_kit/quickbooks_pro/2010/pro_premier_rg.pdf#page=34) | The inventory transfer picker combines checkboxes, a search box and on-hand quantities. | F2 supports a persistent checked set across queries. Each choice keeps its original catalog row, including duplicate SKUs. The separate variant chooser accepts exactly one row. |

## Data and review boundaries

The register reads the top-level invoice XML files in the current workspace. For Drive this is the latest local mirror. Use the Drive add-on to sync or switch folders. Client, category and price files are excluded. The register reports unreadable documents separately and checks the selected file again before opening it.

The editor remains the only place to change a document. Opening an existing file requires explicit approval before editing. The blue title band, commands, stock feedback and line selections are editor controls. The 2019 and Compact PDF samples use the same example invoice and the existing paper layout engine.
