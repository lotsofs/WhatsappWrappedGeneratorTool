# Done

Finished [TODO](TODO.md) items, newest first. A code can be reused once its item is finished, so it may appear here more than once; the date tells them apart. An item's detail section (evidence, plan) is deleted when it is finished; it is in git history: `git log -S "## CODE " -- docs/`.

"Change" is one line, usable as a commit message. "Why / how" is one or two short sentences: the cause and the fix, then how it was verified.

| Date | Code | Area | Change | Why / how |
|---|---|---|---|---|
| 2026-12-15 | — | Docs | Fix a typo in the README's examples | "Examples Wrapped images" now reads "Example Wrapped images". |
| 2026-12-15 | — | Licence | License the project under MIT and trim the README | It had no licence, so nobody could reuse it; the README and the release zip now carry it too. The README also lost its build-from-source details and some wordiness. |
| 2026-12-15 | — | Docs | Shorten the README's unzip step | It explained too much; it now just says to unzip, then run the exe. |
| 2026-12-15 | — | Docs | Move the README's example pictures to an Examples section at the bottom, the person's card first, and say to unzip before running | The pictures pushed the setup steps far down the page; "What you get" now links to them. Running the exe from inside the zip leaves the decrypter behind, so How to run now says to unzip first. Checked the README's headings and the link's anchor. |
| 2026-12-14 | — | Build | Leave SkiaSharp's native .pdb files out of the published build | They landed beside the exe in build\ and would have gone into the release zip. Republished: build\ holds only the exe, crypt15-decrypt\ and README.md, and the 1.0 zip made from it runs from a fresh unzip. |
| 2026-12-14 | — | Docs | Show an example timeline and person's card in the README | Readers couldn't see what the tool makes; the pictures come from a real Wrapped drawn from a copy of analysis.db with every contact renamed (Alice, Bob, …). A check of both pictures against every real contact name found none, and it did catch a planted one. |
| 2026-12-14 | DEC | Decrypt | Decrypt backups with crypt15-decrypt, a git submodule whose exe the build puts in a crypt15-decrypt folder beside WhatsAppAnalysis.exe; publish ships README.md too | `wa` had no decryption of its own; it now runs the separately written decrypter with the key file's path and turns a wrong key into the guide's "type it again". Made-up backups decrypt byte for byte and the guide's transcripts match the earlier decrypter; the real backup decrypts to the same SHA-256 with the usual counts. Publish now copies README.md into build\, checked identical. |
| 2026-12-14 | — | Setup | Start WhatsApp Wrapped Generator Tool: a SQL build of analysis.db from a WhatsApp backup and a Wrapped of charts and cards per year, with a step-by-step guide; decryption to follow | Turns a decrypted msgstore.db into analysis.db and a Wrapped per year and for all time; decrypting the backup itself is still to be worked out (DEC). Built without warnings, and scripted runs on made-up data gave the expected Wrapped files. |
