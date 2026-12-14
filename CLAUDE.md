# CLAUDE.md

## What this is

A .NET 8 console tool, `wa`, that decrypts an Android WhatsApp crypt15 backup and builds `data\analysis.db`, a tidy SQLite database for plain-SQL analysis. The README is a short intro for users; the exe's guide (`Guide.cs`) explains its use.

The repo is public. Details personal to this PC (paths, counts from the user's own backups) are in `CLAUDE.local.md`, which is git-ignored: never put them in committed files.

## Privacy: hard rule

**Never bring the user's WhatsApp data into context.** Everything in context is sent to Anthropic's servers, and the user wants their chats and key kept on this PC.
- Never open `data\*` (msgstore.db, wa.db, analysis.db, .vcf, the key) or the backup folders named in `CLAUDE.local.md` with Read. `build\` is the user build's folder and holds the same kinds of files (`input\` with the backups and `key.txt`, `output\` with the databases; older versions left databases beside the exe): same rule. So are the `WhatsApp Wrapped <year>\` folders (`WhatsApp Rewind <year>\` before the rename) in `output\` (and left over beside the exe) in `build\` and `data\`: their file names and contents are names, counts and the last messages of each chat. Test the Wrapped on a made-up analysis.db instead.
- Never run a query or command whose output contains message text, contact or group names, phone numbers, JIDs, media file names or key bytes.
- **Allowed in output:** schema, row counts, shares, date ranges, hashes, type codes, MIME types and errors.
- When a check needs real values, the code picks and uses them itself and prints only a count. For example, the vCard test chose two numbers inside a script and printed "2 of 2 matched".
- Content-level checks are for the user to do in DB Browser.
- Never print the key, and never write it into code, docs or commits.

## Build and run

```
dotnet build -c Release                    # src\WaTool, assembly name WhatsAppAnalysis
dotnet publish src\WaTool -c Release       # the user build: build\WhatsAppAnalysis.exe, one self-contained file, no .NET needed
wa update | wa decrypt ... | wa build ...  # wa.cmd at the repo root runs it via dotnet run, with WATOOL_DATA=<repo>\data
```

From Git Bash run `./wa.cmd`. PowerShell scripts are disabled on this machine, so it is a batch file. Inputs (key, backups, .vcf, myName.txt) are read from `input\` and outputs (decrypted databases, analysis.db, the Wrappeds) written to `output\`, both in the folder `WATOOL_DATA` names, else the exe's own folder; the exe knows nothing of the repo. F5 in VS Code makes the user build in `build\`, then debugs the Debug build (`src\WaTool\bin\Debug`) with `WATOOL_DATA` set to the repo's `data\`, in its own console window; `.vscode\launch.json` holds the args. The build has no warnings (`TreatWarningsAsErrors`).

A release is a zip made by hand from the published exe: a `WhatsAppAnalysis-<version>\` folder with the exe, README.md and `licences\` with the font and emoji licences, the .NET runtime's LICENSE and THIRD-PARTY-NOTICES, SkiaSharp's THIRD-PARTY-NOTICES and a THIRD-PARTY-NOTICES.txt for the NuGet packages. The version is `<Version>` in the csproj. `WhatsAppAnalysis-*` files at the repo root (the zip, its release notes) are git-ignored.

## Layout

- `src\WaTool\`:
  - `Strings.cs`: every text a user sees (console, errors, the Wrapped's text files, cards, charts and page, and the names of the files and folders read and written), as constants and small functions in `S`, with `S.Culture` for numbers and dates and `S.Dates` for date patterns. Sentences stay whole with their values passed in; a line with boxed parts on a card or chart is a template whose `{placeholders}` become boxes (`Parts` in `WrappedCard.cs`). New user-facing text goes here, not in the other files. Not in it: WhatsApp's own file names, analysis.db's tables and columns, older versions' file names, and the command line's commands and options.
  - `Crypt15.cs`: decryption, for now a stand-in that says this version can't decrypt yet; how to decrypt is still to be worked out (DEC in `docs\TODO.md`).
  - `KeyFile.cs`: reads the key, 64 hex digits in `key.txt` (or `key`); WhatsApp's own `encrypted_backup.key`, which only a rooted phone gives, isn't supported.
  - `Builder.cs`: attaches the sources read-only as `ms` and `wa`, runs `sql\*.sql` in name order, prints counts.
  - `VCard.cs`: reads the .vcf: FN as the name, and N's given and family name for `contacts.first_name`/`last_name`.
  - `Guide.cs`: plain `wa` in a console someone can type in (double-click, F5, `wa` in a terminal): a guide in steps. What it does and doesn't do; with a key and backup from last time, start over (moves them, the .vcf and myName.txt to `input\previous\`, offered again in each step) or use them; the key typed in (checked by `KeyFile.Parse`, saved as key.txt), the backup (opens the input folder; explains a .crypt14), contacts (any .vcf, or skip), the name (myName.txt); then `Start.Analyse` with each part shown (a `WrongKeyError` offers to type the key again), a checkbox list of all time and every year with counts (`Wrapped.YearCounts`; the newest ticked), each Wrapped made with its progress (`Wrapped.Write`'s `status`), a report, and a wait for a key. `WATOOL_GUIDE=1` runs it with redirected input for scripted checks: every answer, and every key press, is a line, and the year list takes a typed line ("2024, 2020-2023", "all time", or empty).
  - `Start.cs`: plain `wa` with redirected input: makes the input and output folders and lists missing files (and writes nothing, even with an analysis.db already there), or decrypts and builds when a file is newer than analysis.db (`IsOutOfDate`, `Analyse`, shared with the guide; `Decrypt`, shared with `wa decrypt` too), then shows counts, writes the Wrappeds (the newest year always; every earlier year with counted messages, from `Wrapped.Years`, and all time only when its HTML is missing or older than analysis.db, the exe or myName.txt). The backup is `FindBackup`'s, and contacts are the newest .vcf in `input\`, whatever its name (`FindVcf`, used by every command).
  - `Program.cs`: commands.
  - `Wrapped.cs`: "WhatsApp Wrapped <year>" beside analysis.db, in its `People\` a TXT per contact (who they are: names, then numbers and privacy IDs with first and last use; then messages with text in the 1-on-1 chat, by kind: count, change from the year before, rank, shares, media sent each way, average and longest message in words, top 10 emoji, busiest day, streak, per month and hour, the last 10 messages); written on every start, or by `wa wrapped` (`--year` for an earlier year, to 31 December; `--year all` for "WhatsApp Wrapped All Time", from the first counted message). `Write` is an outline: one method per query (`ReadCounts`, `ReadMedia`, `ReadLastLines`, `ReadWordsAndDays`, `ReadNames`, `Identities`, `ReadDays`), sharing the SQL pieces `OneOnOne` and `WithText`, then the files; `Report` writes the TXT one method per section. A `Period` (start, last day, all time or not) carries the difference: month slots in `Counts` run over all its months, and dates get the year in all time.
  - `WrappedCard.cs`: the picture card beside each TXT (same name, `.svg`, and a `.png`), one method per block; people by first name (the .vcf's whole given name where it gave one, else the name's first word), the headline by first and last name where the .vcf gave them; the user's name comes from an optional `input\myName.txt`, else "me" and "I". Emoji are Noto images from `emoji\noto-emoji.zip` (embedded; 72 px emoji plus region flags scaled to 72 px high, packed from googlefonts/noto-emoji, licences beside it), drawn as data-URI `<image>`s, else as text. `Parts` and `Boxed` make the lines with boxed parts, which the years chart uses too.
  - `WrappedSvg.cs`: what the cards and charts share. All text is Fredoka from `fonts\` (Regular and Bold subsets, embedded, OFL beside them): WOFF2 as `@font-face` in each SVG, the TTFs given to Svg.Skia, and measured with SkiaSharp (`Width`, `Fit`) to place the boxes. `SvgDocument`, `Panel` and `SmallPrint` are the frame every card and chart has; `SaveSvg` writes each SVG with the PNG `Png` draws from it with Svg.Skia at twice the size; `Text`, `Esc`, `F`, `Plain` and `Shorten` write SVG.
  - `WrappedCharts.cs`: the year charts at the top of the Wrapped folder (the per-person files are in its `People\`), an SVG and a PNG each: `ChartData` (weekly points every 7 days from 1 January, running totals from `Counts.Days`, each week's top 10, everyone ever in it with colours: the dataviz skill's categorical palette for the year-end top 8, the same hues half white for the rest, grey for the rest of the year's top 25; per-day totals for this year and every year before it in the backup), the shared frame, month axis and end labels. Beside them `Everyone.svg`/`.png`, the card with all contacts' `Counts` added up (`Together` in `Wrapped.cs`) and no rank line, but under the longest messages who wrote theirs and who got the user's (`Side.LongestBy`). One file per chart: `WrappedTimeline.cs` (the running totals as lines; names at the ends pushed apart; tooltips per point, CSS hover in browsers), `WrappedRanks.cs` (bump chart), `WrappedRace.cs` (bar race per day, with `Daily`, each day's totals and top 10, which growth uses too; bars on a straight scale, or on a log scale of 1 + the count when `LogBars` is set to true, as on growth: the SVG holds each day's totals and places and a script that plays them in a browser, 0.8 s a week, places gliding over about 0.6 s; the PNG is drawn from a copy without the script), `WrappedGrowth.cs` (the race without swaps: the year-end top 25 and anyone else ever in a daily top 10, in a fixed order on one scale, the count and the day's rank in brackets), `WrappedCalendar.cs` (heatmap; in all time a strip per year, newest on top), `WrappedYears.cs` (this year against every earlier year, in greys that fade with age; `Every year` in all time). In all time the timeline and ranks step by month and the month axis shows years.
  - `WrappedPage.cs`: `WhatsApp Wrapped <year>.html` in the Wrapped folder, every chart and then every person's card on one page, each SVG in an iframe scaled to the page's width (so the race's script runs).
  - `TextStats.cs`: splits message text into words and emoji for the Wrapped.
  - `EmptyTables.cs`: after each decrypt, writes `<name> (no empty tables).db` beside it, for browsing; the build reads the full copies.
  - `Files.cs`: replaces an output file, with a plain error when it's open in DB Browser.
  - `Db.cs`: opens a database without pooling (so the file is free once it's closed), and runs and reads queries, for every other file.
  - `UserError.cs`: `UserError`, an error the user can fix, printed without a stack trace; `WrongKeyError`, after which the guide offers to type the key again.
  - `ConsoleWindow.cs`: in a console window wa has to itself (double-click, debugger), waits for a key after an error or the list of files to add; a run that went fine closes right away (the debugger always waits).
- `sql\`: the build, embedded in the exe as resources (`sql/<name>`), so an edit needs a rebuild. Temp tables made by `02_contacts.sql` (`jid_contact`: msgstore JID row → `contacts.id`, with a person's privacy-ID device rows and recorded number changes already folded into one contact) are used by the later scripts. A wa.db is only attached when `build --wadb` names one: the phone's `wa.db.crypt15` backup was found to have an empty `wa_contacts` (2026-12-13), so it isn't used. Without one, `wa` is an in-memory database with an empty `wa_contacts`, so scripts never need a special case.
- `queries\examples.sql`: starter queries for the user.

## Verifying a change

There is no test project. Checks:
- Decryption: the checks in DEC's plan (`docs\Tasks.md`), and a real backup decrypted to the same SHA-256 as an earlier decrypt of it.
- Builds and Wrappeds compared by counts with the last ones. Those come from the user's own backups, so they're in `CLAUDE.local.md`.
- All output aggregate-only, as above.

## Tracked work

Start at [docs/TODO.md](docs/TODO.md): open items by three-letter code, with detail in [docs/Tasks.md](docs/Tasks.md). Finished work goes to [docs/DONE.md](docs/DONE.md), one row per commit. There is no CHANGELOG: this is a personal tool. Don't leave `// TODO` comments; add an index row instead.
