# Google Drive and client prices

## First connection

1. Enable the Google Drive API in your own Google Cloud project. Configure the consent screen, add your account as a test user if applicable and create a **Desktop app** OAuth client. Download its client JSON locally. No credentials ship with this build.
2. In **Google Drive**, leave full access unchecked to work with app-authorized files. Choose **შესვლა** and open the Desktop client JSON. Finish consent in the system browser. **გაუქმება** or closing the dialog cancels the pending operation. Cancelled transfers keep any completed file writes.
3. In limited mode create a new dedicated folder with **შექმნა**. For an existing folder of unrelated, previously uploaded XML files, opt into full Drive access before sign-in. This lets the application access the entire Drive. Its sync operation is confined to the selected folder. Sign out before changing scopes. A shared folder can contain personal details and negotiated prices. Check who has access.
4. Select a folder in the list and press **არჩევა**. Names are followed by their Drive IDs. The selection persists. **ლოკალური ასლები** opens this account and folder's local mirror. Select a Drive folder and use **Drive ფაილები** to open a remote invoice or inventory workbook directly. Invoice files are opened locked in the mirror. A differing local file is preserved until you sync and resolve the conflict. Workbooks are read in memory. Select the workbook again for updated stock.
5. Save new invoices in the default mirror. Files saved elsewhere remain outside sync. Saved client details and prices update the active workspace's sidecar. Use **სინქრონიზაცია** to exchange the saved files. Confirm the account and folder. Check the results before leaving. New changes on other machines appear on the next manual sync.
6. **გასვლა** attempts to revoke Google access, clears local OAuth material and returns to the separate local workspace. Offline revocation can fail. In that case remove the grant in your Google account. Local invoice caches remain on disk under %LocalAppData%/GLGOffice/Invoices. Google tokens and OAuth configuration use Windows DPAPI for the current user. Invoice and client XML files themselves are plaintext.

## Sync rules

* Each selected account and folder pair gets its own local cache. Only direct XML files and client logo PNGs referenced by the resolved directory are considered. No subfolder traversal, PDF sync or automatic deletion. A one-sided file is copied back, including after a deletion. Renames are new files.
* The engine compares each file with its last synchronized digest and validates both sides. It downloads XML for comparison on each pass. Duplicate remote names, invalid XML and conflicting edits are reported. Updates recheck the Drive version before upload and send If-Match when a response ETag is present. Concurrent edits during the final request are still possible.
* When both copies changed or different versions have no common baseline, the review opens before transfers start. The first sync after this upgrade can ask about existing differences. Duplicates, invalid XML and broken references remain errors. Review the log for failed or skipped items.
* Opened XML invoices start locked. The edit button asks for confirmation. Saved changes to older invoices also count as new price saves. The editor checks for file changes before overwriting its open file.
* Linked logos are immutable files named `ClientLogo-<sha256>.png` beside Clients.xml. Missing copies transfer before the related XML. The app verifies incoming PNG size and name against the content. It leaves other images and obsolete files alone. Embedded logos travel in XML. Sync review shows a compact image fingerprint in place of Base64.
* Clients owns Clients.xml and Clients.Categories.xml. Invoices owns Prices.xml. Upgrade all workstations together. The Clients desktop app edits the same local directory. Sync from Invoices when you finish editing. Saving an invoice creates missing clients and updates their most recent prices. Changes to master contact records belong in Clients. Archived clients are hidden from the picker.
* The first load of a temporary combined sidecar writes an original copy to Backups beside the local mirror and separates the data. The next manual sync upgrades the remote pair. Upgrade every workstation before syncing. Changes to separate XML files cannot be committed atomically by Drive. Rerun interrupted syncs.
* Link prices by stable client ID. For matching an invoice use tax ID when present, otherwise normalized legal name. Each product uses its article or a name and unit fallback. Sync tracks client and category IDs and individual price keys. Edits to different records can merge automatically. A new timestamp alone does not trigger review.
* Choose **კლიენტის არჩევა** before adding products. A matching price replaces the catalog default. For existing lines the picker offers to apply the selected client's prices. Opening a historical invoice preserves its stored prices.

## Resolve sync conflicts

The add-on is labelled **Google Drive**. In conflict review, **Local** is the working copy on this computer and **Remote** is the copy in the selected folder. Select a row to inspect the changed fields below. An invoice choice covers the entire XML document. Each client, category or price choice covers one record, including all fields of that record. You cannot accidentally mix bank details or individual items from two invoice versions.

| Command | Effect after confirmation |
| --- | --- |
| Use local | Upload the local version and replace the remote copy. |
| Skip | Preserve both versions and ask again next sync. |
| Use remote | Download the remote version and replace the local copy. |

Bold green marks the version to keep. Red strikethrough marks the version to replace. The footer acts on all pages. **Undo** reopens a single row. Unchosen rows stay pending. Use **Tab**, **Space**, **Ctrl+PgUp** and **Ctrl+PgDn** to work with the keyboard. **Esc** cancels review before any transfers.

**Confirm** summarizes how many versions will be replaced on each side. A declined prompt keeps the review open. Originals of conflicting updates are backed up locally under **Backups/Sync-…/Local** and **Drive** beside the Invoices directory. The log shows the backup path. Protect backups as you would your invoices.

If either copy changed during review, sync reports an error for that file or linked directory. Run sync again to inspect the new values. Google Drive cannot commit multiple files as one transaction. After transfers start, cancellation or an error can leave completed transfers in place.

## Integration

GLGOffice.Sync.Abstractions defines IRemoteFolder. GLGOffice.Drive implements it and owns Google-specific transport, sign-in and token storage. The invoice workspace owns merge and validation rules. References are resolved at build time. No external DLLs are discovered or loaded dynamically.

Google documentation

- https://developers.google.com/identity/protocols/oauth2/native-app
- https://developers.google.com/workspace/drive/api/guides/api-specific-auth
- https://developers.google.com/workspace/drive/api/guides/manage-uploads
