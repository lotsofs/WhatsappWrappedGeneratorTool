# Tasks

Detail for the items in [TODO.md](TODO.md). Every check here prints counts, shares and type codes only, never message text, names or numbers (see [CLAUDE.md](../CLAUDE.md)).

## DEC — Decryption

**What:** `Crypt15.Decrypt` only says this version can't decrypt yet, so the guide and plain runs stop at the backup; `wa build` on a msgstore.db decrypted elsewhere still works. How to decrypt the backup is still to be worked out.

**Plan:** once it is known, write it into `Crypt15`, keeping what the rest of the tool calls and expects:
- The key: `KeyFile.Read(path)` already gives the key's bytes from the 64 hex digits.
- `Crypt15.Decrypt(rootKey, inPath, outPath)`: nothing at `outPath` changes unless it all checks out; temp files beside it, put in place with `Files.Replace`. A wrong key throws `WrongKeyError` (the guide then offers to type it again), so it must be told apart from a damaged backup before anything is unpacked. Backups run to gigabytes, so they are streamed.
- Errors are `UserError`s with their texts in `S.Errors`, beside `BackupNotFound` and `WrongKey`; `NoDecryptionYet` goes.

**Verify:** without printing key bytes, text or names:
- the real backup gives the same SHA-256 as an earlier decrypt of it;
- the key with spaces and line breaks in it gives the same output;
- a wrong key gives `WrongKeyError` and writes nothing, and with `WATOOL_GUIDE=1` the guide offers to type it again;
- damaged and wrong-kind files give plain errors, with no stack trace;
- then the usual made-up Wrapped and real-data count checks.

**Docs:** README (How to run), CLAUDE.md (the Crypt15.cs line).

## NUM — Number changes WhatsApp didn't record

**What:** `02_contacts.sql` merges the number changes WhatsApp records (`ms.message_system_number_change`), following chains, so old and new IDs share one contact. Someone who got a new number without the change-number feature, and just started messaging from it, is still two contacts. The user chose recorded changes only for now.

**Plan:** if the user wants it, `input\links.txt` with lines `+<old> = +<new>`, read like the .vcf into a temp table and added to `temp.key_change` (as phone keys, with the build time as the change time), so the same chain walk merges them.

**Verify:** on made-up data, a linked pair ends on one contact and a chain through a recorded change too. Real data: the "number changes" line counts the links, and the Wrapped total for 2026 stays the same (the baseline is in CLAUDE.local.md).

**Docs:** README's `input` list and its `contacts` description.

## MSK — Masked numbers used as names

**What:** WhatsApp's `lid_display_name` holds a masked number, such as "+1∙∙∙∙∙∙∙∙33" (the country code and the last two digits), for people known only by a privacy ID. In the December backup, every row was a mask and none had a `username`. `02_contacts.sql` now uses a mask only when no number is known (name_source 'masked number'). That still leaves some contacts with a mask. The user put off guessing until later.

**Plan:** guess from the mask. Parse the country code, the last two digits and the total length (the dots count the hidden digits). Look for numbers of that shape among the .vcf numbers, and among the contact cards shared in chats (`ms.message_vcard`, which hold names and numbers). If exactly one number fits, name the contact from it with name_source 'guess from masked number'. Otherwise keep the mask. A unique fit is only as good as the address book is complete (see WAD).

**Verify:** the number of guesses; on made-up data, two fitting numbers give no guess. Counts only; the user checks a few guesses against the phone.

**Docs:** README's `contacts.name_source` values.

## WAD — Contact names

**What:** without an address book, a contact's name is the name they set themselves (`lid_display_name`), else their phone number, else the masked number WhatsApp shows for a privacy ID with no known number (see MSK). The phone's `wa.db.crypt15` backup is no help: reproduced 2026-12-13, its `wa_contacts` table is empty, and the user found nothing useful in its other tables, so the tool no longer decrypts it.

**Plan:** the user exports the phone's contacts (Contacts app → Export) and puts the .vcf file in `build\input\`. Running the exe then rebuilds, because the .vcf is newer than `analysis.db`. First try, 2026-12-13: it named only a small share of the contacts, which looks like part of an address book; check how many contacts the phone has, and whether the export covered all accounts (phone, SIM, Google).

**Verify:** `wa build` with `WATOOL_DATA` set to `build\` shows `vcard` in the "contact names from" line and a ".vcf: N numbers read" line. Check the share of group messages from others whose sender has a `vcard` name, including senders with privacy IDs (@lid), which only match where `jid_map` knows their number. Counts only, as everywhere.

**Docs:** README, if the export steps on the phone differ from the ones it gives.

## TYP — Unlabelled message type codes

**What:** `sql/01_lookups.sql` labels only the codes that were confirmed from non-content signals in the July backup: MIME types and the table a code's rows link to (`message_location`, `message_poll`, `message_vcard`, `message_view_once_media`, `message_revoked`, `message_album`). The rest show as `other (N)`. Codes seen in the July build: 116, 10, 11, 92, 27, 24, 36, 117, 118, 81.

In 2026's 1-on-1 chats of the December backup, 25, 32 and 55 also appear (25 and 32 with text).

**Evidence:** none of these codes has a media row except 117 and 81, nor text except 92 and 24, nor a system or call row.

**Plan:** look at a few rows of each code yourself in DB Browser (`SELECT * FROM v_messages WHERE type = 'other (116)'`). Also look for which msgstore tables their `_id`s appear in. Then add the labels you can confirm.

**Verify:** after a rebuild, `SELECT type, COUNT(*) FROM messages WHERE type LIKE 'other%' GROUP BY 1` lists only the codes still unknown.

**Docs:** README's table description, if a label changes how a type should be read.

## LIB — SQLite library with a known vulnerability

**What:** `dotnet list src\WaTool package --vulnerable --include-transitive` (2026-12-13) reports SQLitePCLRaw.lib.e_sqlite3 2.1.11, which comes in through Microsoft.Data.Sqlite 10.0.8. It is advisory GHSA-2m69-gcr7-jv3q (CVE-2025-6965, High): SQLite before 3.50.2 can corrupt memory when a query has more aggregate terms than available columns. The advisory names no patched SQLitePCLRaw version; its remedy is SQLite 3.50.2 or later. The tool runs only its own fixed queries on the user's own backup, so the practical risk is low, but the shared exe carries the flagged library. The build doesn't warn because NuGet audits only direct packages by default.

**Plan:** NuGet has SQLitePCLRaw.lib.e_sqlite3 up to 2.1.14 and a 3.x line (SQLitePCLRaw.bundle_e_sqlite3 3.0.x). Find which release bundles SQLite 3.50.2 or later (its release notes, or `SELECT sqlite_version()` at run time). Add an explicit `PackageReference` to that bundle in `WaTool.csproj`, so it overrides the transitive one. Consider `<NuGetAuditMode>all</NuGetAuditMode>`, so the build fails on transitive advisories too.

**Verify:** the `--vulnerable --include-transitive` list is empty; `sqlite_version()` is 3.50.2 or later; the decrypter test file still decrypts byte for byte; the December build gives the counts in CLAUDE.local.md; the published exe still runs without .NET.

**Docs:** none beyond this item.

## OLD — Backups from older WhatsApp versions

**What:** the build assumes a recent msgstore.db schema. Reproduced 2026-12-13: an old sample backup (no longer on this PC) decrypted, then the build stopped with `02_contacts.sql failed: no such table: ms.jid_map`. Other scripts may assume more recent tables after that one.

**Plan:** with an old backup, list the tables it lacks compared with the July backup (table names only). Where a script needs a missing table, create an empty stand-in of the same shape first, as `Builder.cs` already does for `wa.wa_contacts`, so the scripts need no special case.

**Verify:** the old backup builds, and the July backup still builds with the counts in CLAUDE.local.md.

**Docs:** README, if some tables stay empty for old backups.

## ANA — Analysis questions

**What:** the repo turns the backup into tidy tables, but the analysis itself is still to be decided. The user put it off for later.

**Plan:** choose the questions (for example activity over time, who starts conversations, reply times, words and emoji). Write each as a query in `queries\`, or as a view in `sql\06_views.sql` if other queries build on it.

**Verify:** each query runs against analysis.db in the output folder, and its results look plausible.

**Docs:** README's list of tables and views, for new views.
