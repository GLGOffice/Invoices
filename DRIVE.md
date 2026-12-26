# Google Drive and client prices

## First connection

1. Enable the Google Drive API in your own Google Cloud project. Configure the consent screen, add your account as a test user if applicable and create a **Desktop app** OAuth client. Download its client JSON locally. No credentials ship with this build.
2. In **Google Drive**, leave full access unchecked to work with app-authorized files. Choose **შესვლა** and open the Desktop client JSON. Finish consent in the system browser. **გაუქმება** or closing the dialog cancels the pending operation. Cancelled transfers keep any completed file writes.
3. In limited mode create a new dedicated folder with **შექმნა**. For an existing folder of unrelated, previously uploaded XML files, opt into full Drive access before sign-in. This lets the application access the entire Drive. Its sync operation is confined to the selected folder. Sign out before changing scopes. A shared folder can contain personal details and negotiated prices. Check who has access.
4. Select a folder in the list and press **არჩევა**. Names are followed by their Drive IDs. The selection persists. **ლოკალური ასლები** opens this account and folder's local mirror. Select a Drive folder and use **Drive ფაილები** to open a remote invoice or inventory workbook directly. Invoice files are opened locked in the mirror. A differing local file is preserved until you sync and resolve the conflict. Workbooks are read in memory. Select the workbook again for updated stock.
5. Save new invoices in the default mirror. Files saved elsewhere remain outside sync. Saved client details and prices update the active workspace's sidecar. Use **სინქრონიზაცია** to exchange the saved files. Confirm the account and folder. Check the results before leaving. New changes on other machines appear on the next manual sync.
6. **გასვლა** attempts to revoke Google access, clears local OAuth material and returns to the separate local workspace. Offline revocation can fail. In that case remove the grant in your Google account. Local invoice caches remain on disk under %LocalAppData%/GLGOffice/Invoices. Google tokens and OAuth configuration use Windows DPAPI for the current user. Invoice and client XML files themselves are plaintext.

## Sync rules

* Each selected account and folder pair gets its own local cache. Only direct XML files are considered. No subfolder traversal, PDF sync or automatic deletion. A one-sided file is copied back, including after a deletion. Renames are new files.
* The engine compares each file with its last synchronized digest and validates both sides. It downloads XML for comparison on each pass. Duplicate remote names, invalid XML and conflicting edits are reported. Updates recheck the Drive version before upload and send If-Match when a response ETag is present. Concurrent edits during the final request are still possible.
* On an invoice conflict the original local and Drive versions stay in place. A copy of the remote version goes to Conflicts beside the Invoices directory. Compare the two. To choose Drive, first back up the local file outside the mirror, then replace it with the conflict copy under its original name and sync. To retain both, save the local version separately under a different name before doing that. Further corrections can then be made with explicit edit approval.
* Opened XML invoices start locked. The edit button asks for confirmation. Saved changes to older invoices also count as new price saves. The editor checks for file changes before overwriting its open file.
* One Clients.xml and one Prices.xml per workspace use separate V1 contracts owned by Clients and Invoices respectively. The Clients desktop app edits the same local directory. Sync from Invoices when you finish editing. Saving an invoice creates missing clients and updates their most recent prices. Changes to master contact records belong in Clients. Archived clients are hidden from the picker.
* The first load of a temporary combined sidecar writes an original copy to Backups beside the local mirror and separates the data. The next manual sync upgrades the remote pair. Upgrade every workstation before syncing. Changes to two different XML files cannot be committed atomically by Drive. Rerun interrupted syncs.
* Link prices by stable client ID. For matching an invoice use tax ID when present, otherwise normalized legal name. Each product uses its article or a name and unit fallback. Independent UTC timestamps resolve client and price updates. Keep clocks synchronized.
* Choose **კლიენტის არჩევა** before adding products. A matching price replaces the catalog default. For existing lines the picker offers to apply the selected client's prices. Opening a historical invoice preserves its stored prices.

## Integration

GLGOffice.Sync.Abstractions defines IRemoteFolder. GLGOffice.Drive implements it and owns Google-specific transport, sign-in and token storage. The invoice workspace owns merge and validation rules. References are resolved at build time. No external DLLs are discovered or loaded dynamically.

Google documentation

- https://developers.google.com/identity/protocols/oauth2/native-app
- https://developers.google.com/workspace/drive/api/guides/api-specific-auth
- https://developers.google.com/workspace/drive/api/guides/manage-uploads
