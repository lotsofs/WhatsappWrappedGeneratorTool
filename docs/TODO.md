# TODO

Open work in this repo, by three-letter code. Each code links to its section in the detail doc named in the group heading: what is wanted, the evidence, a plan, how to verify it, and which docs to update when it is done. Within a group, rows are in suggested order of work. Severity is High, Medium or Low.

When an item is finished, delete its row here and its section in the detail doc, and log it in [DONE.md](DONE.md). When work turns up a defect that isn't being fixed now, add both.

## Tasks — [Tasks.md](Tasks.md)

| Code | Area | Summary | Severity |
|---|---|---|---|
| [DEC](Tasks.md#dec--decryption) | Decrypt | The exe can't decrypt backups yet: `Crypt15.Decrypt` is a stand-in until the decryption is worked out, keeping the wrong-key check the guide relies on | High |
| [MSK](Tasks.md#msk--masked-numbers-used-as-names) | Contacts | Contacts known only by a privacy ID are named by a masked number like "+1∙∙∙∙∙∙∙∙33" (country code and last two digits); guess them by matching the mask against .vcf numbers and shared contact cards, marked as guesses. Put off by the user for now | Medium |
| [WAD](Tasks.md#wad--contact-names) | Contacts | Contacts show as the name people set themselves or their number (the phone's wa.db.crypt15 holds no contacts, so it's no longer used); a first .vcf export named only a small share of the contacts; check the export was complete, and that names resolve, including for privacy-ID (@lid) senders in groups | High |
| [NUM](Tasks.md#num--number-changes-whatsapp-didnt-record) | Contacts | Recorded number changes are merged into one contact; someone who changed number without WhatsApp's change-number feature is still two. Optional: an `input\links.txt` of `+<old> = +<new>` lines, fed into the same merge | Low |
| [TYP](Tasks.md#typ--unlabelled-message-type-codes) | Messages | Some message type codes have no label and show as `other (N)` in `messages.type` (116, 10, 11, 92, 27, 24, 36, 117, 118, 81, and in the December backup also 25, 32, 55); find out what each is and add it to `sql/01_lookups.sql` | Low |
| [LIB](Tasks.md#lib--sqlite-library-with-a-known-vulnerability) | Build | The exe bundles SQLitePCLRaw.lib.e_sqlite3 2.1.11 (via Microsoft.Data.Sqlite), flagged High (CVE-2025-6965, SQLite before 3.50.2); move to a SQLitePCLRaw bundle with SQLite 3.50.2 or later | Medium |
| [OLD](Tasks.md#old--backups-from-older-whatsapp-versions) | Build | A backup from an older WhatsApp version decrypts but doesn't build: `02_contacts.sql` needs `ms.jid_map`, which old msgstore.db files lack; make the scripts work without it | Low |
| [ANA](Tasks.md#ana--analysis-questions) | Analysis | Decide which analysis questions to answer and write the queries or views for them; only starter queries exist (`queries/examples.sql`) | Low |
