using System.Globalization;

namespace WaTool;

/// <summary>
/// Every text the program shows, in one place to find and translate: the console, errors, the Wrapped's text files,
/// cards, charts and page, and the names of the files and folders it reads and writes. Edit here and rebuild.
///
/// Numbers and dates are written in <see cref="Culture"/> (month and day names, decimal comma or point, thousands
/// separators); <see cref="Dates"/> holds the date patterns, so their order can change too. Sentences are whole, with
/// the values passed in, so a translation can put the words in any order. On the cards and charts, a line with boxed
/// parts is a template: its {placeholders} become the boxes, the text between them plain. The cards' font, Fredoka,
/// covers the Latin alphabet; other letters fall back to Arial. Long translations may need the card's layout adjusted.
///
/// Not here: what other programs name (WhatsApp's msgstore.db.crypt15, the tables and
/// columns of analysis.db, the names older versions gave their files), and the command line's own words (commands
/// such as "wrapped", options such as "--year all").
/// </summary>
static class S
{
    /// <summary>
    /// The language of numbers and dates. InvariantCulture writes English month and day names, 1,234 and 1.5; for
    /// Dutch, for example, CultureInfo.GetCultureInfo("nl-NL").
    /// </summary>
    public static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    /// <summary>The page's language, for browsers and screen readers (the HTML lang attribute).</summary>
    public const string LanguageTag = "en";

    static string N0(long n) => n.ToString("N0", Culture);

    /// <summary>The word for a count: "1 message", "2 messages".</summary>
    static string Plural(long n, string one, string many) => n == 1 ? one : many;

    /// <summary>Where WhatsApp keeps its backups on an Android phone.</summary>
    const string PhoneBackupFolder = @"Android\media\com.whatsapp\WhatsApp\Databases";

    /// <summary>"me", or the user's first name: on the cards and in the charts' small print.</summary>
    public const string You = "me", YouCapital = "Me";
    /// <summary>"I", or the user's first name: where the user is the one doing it, as in the cards' headline.</summary>
    public const string YouSubject = "I";

    /// <summary>"my", or "Sam's".</summary>
    public static string Possessive(string? firstName) => firstName is null ? "my" : $"{firstName}'s";

    /// <summary>
    /// Date patterns (see .NET's custom date and time format strings). A year's Wrapped leaves the year out where it's
    /// clear; all time writes it: hence the pairs.
    /// </summary>
    public static class Dates
    {
        public const string Long = "d MMMM yyyy";            // 3 March 2026
        public const string Short = "d MMM yyyy";            // 3 Mar 2026
        public const string DayMonth = "d MMMM";             // 3 March
        public const string DayMonthShort = "d MMM";         // 3 Mar
        public const string Weekday = "dddd d MMMM";         // Tuesday 3 March
        public const string WeekdayLong = "dddd d MMMM yyyy"; // Tuesday 3 March 2026
        public const string Month = "MMMM";                  // March
        public const string MonthShort = "MMM";              // Mar (upper case on the axes)
        public const string MonthYear = "MMMM yyyy";         // March 2026
        public const string MonthYearShort = "MMM yyyy";     // Mar 2026
        public const string Stamp = "d MMM yyyy HH:mm";      // 3 Mar 2026 14:05, in the text files' last messages
    }

    /// <summary>Names of the files and folders the user sees.</summary>
    public static class Files
    {
        public const string InputFolder = "input", OutputFolder = "output";
        /// <summary>The key file asked for; one named key is accepted too.</summary>
        public const string Key = "key.txt";
        public const string MyName = "myName.txt";
        public const string Analysis = "analysis.db";
        public const string Decrypted = "msgstore.db";
        /// <summary>The decrypter, crypt15-decrypt, in its folder beside the exe (WaTool.csproj puts it there).</summary>
        public const string DecrypterFolder = "crypt15-decrypt", Decrypter = "crypt15.exe";
        /// <summary>Beside each decrypted database: "msgstore (no empty tables).db".</summary>
        public static string WithoutEmptyTables(string stem, string extension) => $"{stem} (no empty tables){extension}";

        /// <summary>The Wrapped's folder: "WhatsApp Wrapped 2026", "WhatsApp Wrapped All Time".</summary>
        public static string Wrapped(string name) => $"WhatsApp Wrapped {name}";
        /// <summary>The page in it: "WhatsApp Wrapped 2026.html".</summary>
        public static string WrappedPage(string name) => Wrapped(name) + ".html";
        public const string AllTime = "All Time";
        public const string People = "People";
        /// <summary>A contact without a name, in file names and on their card.</summary>
        public const string Unknown = "Unknown";
        public const string Everyone = "Everyone", Timeline = "Timeline", Ranks = "Ranks", Race = "Race", Growth = "Growth",
                            Calendar = "Calendar", PersonOfTheDay = "Person of the day", EveryYear = "Every year";
        public static string YearsAgainst(int year) => $"{year} vs earlier years";
        /// <summary>A chart's twin on a logarithmic scale, beside it: "Timeline (log scale)".</summary>
        public static string LogScale(string chart) => $"{chart} (log scale)";
    }

    /// <summary>A double-click or plain run (Start.cs).</summary>
    public static class Start
    {
        public const string Title = "WhatsApp Wrapped - Analysis tool";
        public static string InputFolder(string dir) => $"Input folder:  {dir}";
        public static string OutputFolder(string dir) => $"Output folder: {dir}";
        public static string NotAKey(string file) => $"{file} in the input folder doesn't hold a 64-digit key.";
        public const string Reading = "Reading your backup. This can take a minute...";
        public const string Done = "Done.";

        public static string YourChats(DateTime from, DateTime to) =>
            $"Your chats, {from.ToString(Dates.Long, Culture)} to {to.ToString(Dates.Long, Culture)}:";
        /// <summary>The counts under it, by analysis.db's table.</summary>
        public static readonly (string Table, string Label)[] Counts =
            [("messages", "messages"), ("chats", "chats"), ("contacts", "contacts"), ("reactions", "reactions"), ("calls", "calls")];
        public static string EverythingIn(string path) => $"Everything is in {path}";
        public const string OpenWith = "Open it with a DB viewer of your choice.";

        public static string WrappedWritten(string name, int contacts) =>
            $"{Files.Wrapped(name)}: Charts of the year, and a text file and a shareable picture card for each of {N0(contacts)} contacts, in";
        public static string OpenPage(string page) => $"{page} shows all on one page.";
        public static string EarlierYears(int count) => $"Earlier years ({count}): ";
        public static string EarlierIn(string dir) => $"  in {dir}";
        public static string AllTimeWritten(string name, int contacts) =>
            $"{Files.Wrapped(name)}: Since the very first message, for {N0(contacts)} contacts, in";

        public const string ContactsHint = """

            For contact names, export your contacts from your phone's Contacts app,
            put the .vcf file in the input folder, and run this again.
            """;
        public static string MyNameHint(string file) => $"""

            For your name on the Wrapped cards instead of "me", put it in {file} in the input folder.
            """;

        public const string PutFiles = "Put these files in the input folder, then run this again:";
        public const string KeyWhat = "A text file with your 64-digit backup key.";
        public const string BackupWhat = $"Your backup. On your phone it's in {PhoneBackupFolder}";
        public const string OptionalContacts = "Optional, for contact names:";
        public const string ContactsFile = "a .vcf file";
        public const string ContactsWhat = "Your contacts, exported from your phone's Contacts app.";
        public const string OptionalMyName = "Optional, for the Wrapped cards:";
        public const string MyNameWhat = "Your name, to show instead of \"me\".";
    }

    /// <summary>
    /// The step-by-step guide a double-click shows (Guide.cs). Only plain ASCII: a console window may not show other
    /// characters.
    /// </summary>
    public static class Guide
    {
        public static string Welcome(string inDir, string outDir) => $"""
            {Start.Title}

            This program turns a backup of your WhatsApp chats into a database to explore, and a
            "WhatsApp Wrapped" for a year: Charts, a card and a text file for each person you chat with.

            What it does:
              - It reads your backup, its key, and your contacts from the input folder.
              - It unlocks and reads them here, on this PC.
              - It writes what it makes to the output folder.

            What it doesn't do:
              - It does not send anything anywhere. It never connects to the internet.
              - It does not change anything on your phone or in WhatsApp, or delete any chats.

            Your key and backup together open all your chats, so keep the contents of these folders to yourself:
              Input:  {inDir}
              Output: {outDir}
            """;
        public const string PressAnyKey = "Press any key to continue.";
        public const string InputEnded = "The input ended before the guide did.";

        /// <summary>The letters typed for yes, no, skip and "the one from last time": lower case.</summary>
        public const string YesLetter = "y", NoLetter = "n", SkipLetter = "s", PreviousLetter = "p";

        public static string Step(int n, string title) => $"Step {n} of 6: {title}";
        public const string KeyTitle = "Your 64-digit key", BackupTitle = "Your backup", ContactsTitle = "Your contacts (optional)",
                            NameTitle = "Your name (optional)", AnalysisTitle = "Reading your chats", WrappedsTitle = "Your Wrappeds";

        /// <summary>The folder in input\ where "start over" puts the files from last time.</summary>
        public const string PreviousFolder = "previous";
        public static string FromLastTime(DateTime backupTime) =>
            $"The input folder still has your key and a backup from {backupTime.ToString(Dates.Long, Culture)}.";
        public const string StartOver = "Start over with a new backup? Type y and Enter for yes, or press Enter to use these: ";
        public static string MovedToPrevious(string dir) => $"Moved the files from last time to {dir}";

        public const string IPhone = """
            Have an iPhone? This program is for Android. iPhone backups are a different format
            it can't read.
            """;
        public const string KeyIntro = """
            Your backup is locked, and this program opens it with the 64-digit key of an end-to-end
            encrypted backup. Only that works: A backup locked with a password, or one that isn't
            end-to-end encrypted, keeps its key where it can't be accessed.

            To make a 64-digit key, in WhatsApp on your phone:
              Settings > Storage and data > Chat backup > Backup settings >
              End-to-end encrypted backup > More options > 64-digit encryption key >
              Generate your 64-digit key
            Type the key it shows below, then tap "I saved my 64-digit key" and Create.

            Already using a 64-digit key? Type it below, then tap "Back up now" on the
            Chat backup screen for a fresh backup.
            Forgotten it? Reset the end-to-end encrypted backup first, then make a new key as above.
            That deletes your backups only, and should not delete the chats on your phone.

            WhatsApp keeps changing its menus, and performs perpetual A/B tests on different phones,
            so yours may be named or ordered a little differently or significantly differently.
            """;
        public const string TypeKey = "Type your 64-digit key (spaces are fine), then press Enter:";
        public const string TypeKeyOrKeep = "Type your 64-digit key, or press Enter to keep the one already in the input folder:";
        public const string TypeKeyOrPrevious = "Type your 64-digit key, or press Enter to use the one from last time:";
        public static string NotAKey(int hexDigits, int others) =>
            $"That isn't a 64-digit key: It has {hexDigits} of the digits 0-9 and letters a-f" +
            (others > 0 ? $", and {others} other characters" : "") + ". Try again:";
        public static string KeySaved(string file) => $"Saved it as {file} in the input folder.";
        public const string KeyReused = "Using the key from last time.";

        public static string BackupIntro(string inDir) => $"""
            Once your phone has made the backup, copy this file from your phone to this PC, using any
            method:
              {PhoneBackupFolder}\msgstore.db.crypt15
            and put it in the input folder (opened for you):
              {inDir}
            """;
        public const string PressEnterWhenThere = "Press Enter when it's there.";
        public static string BackupFound(string file, DateTime time, string size) =>
            $"Found {file}, from {time.ToString(Dates.Stamp, Culture)}, {size}.";
        public const string BackupMissing = "There's no msgstore.db.crypt15 in the input folder yet.";
        public static string Crypt14(string file) => $"""
            {file} is a backup without the 64-digit key (crypt14), which this program can't open.
            Make the 64-digit key as in step 1, let WhatsApp back up again, and copy the new
            msgstore.db.crypt15.
            """;

        public const string ContactsIntro = """
            To show names instead of phone numbers in the output, export your contacts: in your phone's
            Contacts app, open the menu, then Manage contacts > Export contacts. Copy the .vcf file it
            makes to the input folder.
            """;
        public const string ContactsPrompt = "Press Enter when it's there, or type s and Enter to skip: ";
        public const string ContactsPromptPrevious =
            "Press Enter when it's there, type p and Enter to use the one from last time, or s to skip: ";
        public static string ContactsFound(string file) => $"Found {file}.";
        public const string ContactsMissing = "There's no .vcf file in the input folder yet.";
        public const string ContactsSkipped = "Skipped: people will show up as their phone numbers.";

        public const string NameIntro = "Type your name to show it instead of \"me\" in the output, or press Enter to skip:";
        public const string NameKeep = "The output shows the name in myName.txt for you. Type another, or press Enter to keep it:";
        public const string NamePrevious = "The output shows \"me\" for you. Type your name, or press Enter to use the one from last time:";
        public static string NameSaved(string file) => $"Saved it in {file} in the input folder.";

        public static string Unlocking(string size) => $"Unlocking your backup ({size})...";
        public const string LeavingOut = "Copying it without its empty tables...";
        public const string Building = "Building analysis.db:";
        /// <summary>After a part's "...": "Unlocking your backup (1 MB)... done".</summary>
        public const string Done = " done";
        /// <summary>After the list of scripts that "Building analysis.db:" starts.</summary>
        public const string BuildDone = "... done";
        /// <summary>What each of the build's scripts makes, by its file name in sql\.</summary>
        public static string Script(string file) => file switch
        {
            "01_lookups.sql" => "lookups",
            "02_contacts.sql" => "contacts",
            "03_chats.sql" => "chats",
            "04_messages.sql" => "messages",
            "05_extras.sql" => "reactions, calls and more",
            "06_views.sql" => "views",
            "07_contact_ids.sql" => "numbers and IDs",
            _ => Path.GetFileNameWithoutExtension(file),
        };
        public const string UpToDate = "analysis.db is up to date with these files; it isn't made again.";
        public const string WrongKey = "The key doesn't open this backup. Is it the correct key of the phone this backup came from?";
        public const string TryKeyAgain = "Type the key again? Press Enter for yes, or type n and Enter to stop: ";

        public const string ChooseWrappeds = """
            Which Wrappeds shall be made? The newest year is ticked. Tick earlier years to make them
            retroactively, or all time for one Wrapped of everything.
            Up and Down choose a line, Space ticks or unticks it, A ticks all, Enter starts.
            """;
        public const string ChooseTyped = """
            Which Wrappeds shall be made? Type years (such as 2024, 2020-2023), "all time", or press
            Enter for the newest year:
            """;
        /// <summary>Typed for the all-time Wrapped when the input is redirected; case doesn't matter.</summary>
        public const string AllTimeWords = "All time";
        public static string AllTimeItem(DateTime first) => $"All time, since {first.ToString(Dates.Long, Culture)}";
        public static string Messages(long n) => $"{N0(n)} messages";
        public const string NoneTicked = "Nothing is ticked: Tick at least one with Space.";
        public static string NotInList(string what) => $"\"{what}\" isn't in the list. Try again:";
        public const string NoMessages = "There are no messages with text in your one-on-one chats, so there's no Wrapped to make.";

        /// <summary>The line that shows what a Wrapped is being made from, as it goes.</summary>
        public static string Making(string name, string what) => $"  {Files.Wrapped(name)}: {what}";
        public const string Counting = "Counting messages";
        public static string Cards(int n, int of) => $"Cards and text files, {N0(n)} of {N0(of)}";
        public static string Chart(string name) => $"Chart {name}";
        public const string Page = "The page";
        public static string Made(int people, long messages) =>
            $"Done, {N0(people)} {Plural(people, "person", "people")} and {N0(messages)} messages";

        public const string AllDone = "All done.";
        public static string WrappedsIn(string dir) => $"Your Wrappeds are in {dir}. Open the page in each folder in your browser:";
        public static string DatabaseIn(string path) => $"""
            Your chats as a database: {path}
            {Start.OpenWith}
            """;

        /// <summary>A file's size: "850 MB", "1.2 GB".</summary>
        public static string Size(long bytes) => bytes >= 1L << 30
            ? $"{(bytes / (double)(1L << 30)).ToString("N1", Culture)} GB"
            : $"{Math.Max(1, bytes >> 20).ToString("N0", Culture)} MB";
    }

    /// <summary>The commands (Program.cs).</summary>
    public static class Cli
    {
        public static string Error(string message) => $"error: {message}";
        public const string DecryptArguments = "decrypt takes at most three paths: key, backup, output.";
        public const string UpdateArguments = "update takes no arguments; it uses the files in the input folder.";
        public static string BadYear(string given, int firstYear) => $"--year needs a year from {firstYear} on, or \"all\", not \"{given}\".";
        public static string AnalysisNotFound(string path) => $"analysis.db not found: {path}";
        public const string NoDatedMessages = "analysis.db has no dated messages.";
        public static string NoBackupYet(string dir) =>
            $"No backup yet. Copy msgstore.db.crypt15 from {PhoneBackupFolder} on your phone into {dir}";
        public static string UnknownOption(string option, IEnumerable<string> expected) =>
            $"Unknown option {option}; expected {string.Join(", ", expected)}.";
        public static string NeedsPath(string option) => $"{option} needs a path.";

        public static string WrappedWritten(string name, int people, long messages, string folder) =>
            $"{Files.Wrapped(name)}: Charts, and {N0(people)} {Plural(people, "person", "people")} in People, {N0(messages)} messages with text, in {folder}";
        public static string Decrypting(string input, string output) => $"Decrypting {input} -> {output}";
        public static string Decrypted(double megabytes) => $"  done, {megabytes.ToString("N1", Culture)} MB";
        public static string WithoutEmptyTables(string file, int kept, int tables) =>
            $"  {file}: {N0(kept)} of {N0(tables)} tables, the empty ones left out";
        public static string Building(string output, string msgstore, string? waDb, string? vcf) =>
            $"Building {output} from {msgstore}" + (waDb is null ? "" : $" + {waDb}") + (vcf is null ? "" : $" + {vcf}");

        public const string Usage = """
            wa: decrypt a WhatsApp crypt15 backup and build analysis.db from it.

              wa
                  (or double-click) a guide, step by step, to your key, backup and contacts, then analysis.db and the
                  Wrappeds you choose; with its input redirected, say which files to put in input\, or once they're
                  there, make analysis.db and the Wrappeds and show what's in it
              wa update
                  decrypt input\msgstore.db.crypt15, then build
              wa decrypt [key] [backup.crypt15] [output.db]
                  defaults: input\key.txt (or key), input\msgstore.db.crypt15, output\msgstore.db
              wa build [--msgstore p] [--wadb p] [--vcf p] [--out p]
                  defaults: output\msgstore.db, no wa.db, the .vcf in input\ if there is one, output\analysis.db
              wa wrapped [--year YYYY|all] [--analysis p] [--out dir]
                  write "WhatsApp Wrapped <year>" (or "All Time"), charts and a text file and card per contact; defaults:
                  the newest message's year, output\analysis.db, its folder

            Files are in the exe's folder, or in the folder WATOOL_DATA names: inputs in its input\ folder, outputs in output\.
            The key file holds the 64-digit key (spaces allowed).
            """;

        public const string PressAnyKeyToClose = "Press any key to close.";
    }

    /// <summary>Building analysis.db (Builder.cs) and what it prints.</summary>
    public static class Build
    {
        public static string NoDecrypted(string path) => $"Decrypted database not found: {path}. Run `wa decrypt` first.";
        public static string NoWaDb(string path) => $"wa.db not found: {path}";
        public static string NoVcf(string path) => $".vcf not found: {path}";
        public const string NoScripts = "This WhatsAppAnalysis.exe was built without its SQL scripts.";
        public static string ScriptFailed(string script, string error) => $"{script} failed: {error}";

        public static string Rows(string table, long rows) => $"  {table,-10} {N0(rows),9} rows";
        public static string FirstAndLast(string first, string last) => $"  first and last message: {first} to {last}";
        public const string NamesFrom = "  contact names from: ";
        public static string Ids(long phoneOnly, long privacyOnly, long both) =>
            $"  WhatsApp IDs: {N0(phoneOnly)} contacts by phone only, {N0(privacyOnly)} by privacy ID only, {N0(both)} both";
        public static string NumberChanges(long recorded, long people) =>
            $"  number changes: {N0(recorded)} recorded, {N0(people)} people now one contact across numbers";
        public const string NoContacts = "  (no .vcf: Names are the ones people set themselves, else their number)";
        public static string VcfRead(int numbers) => $"  .vcf: {N0(numbers)} numbers read";
    }

    /// <summary>Errors reading the key, the backup and the files.</summary>
    public static class Errors
    {
        public static string KeyNotFound(string path) => $"Key file not found: {path}";
        public static string NotAKey(string path, int bytes) =>
            $"{path} doesn't hold the 64-digit key ({bytes} bytes; a key file has 64 hex digits, spaces allowed).";

        public static string BackupNotFound(string path) => $"Backup not found: {path}";
        public static string NoDecrypter(string path) =>
            $"The decrypter is missing: {path}. It comes with WhatsAppAnalysis.exe, in the {Files.DecrypterFolder} folder beside it: unzip the whole download, not just the exe.";
        public static string DecryptFailed(string message) => $"The backup couldn't be decrypted: {message}";
        public static string DecrypterExit(int code) => $"the decrypter stopped with exit code {code}.";
        public const string NotADatabase = "The backup opened, but it isn't a WhatsApp message database. Use msgstore.db.crypt15.";
        public const string WrongKey = "Decryption failed: Wrong key, or the backup is damaged.";

        public static string CopyFailedCheck(string file) =>
            $"The copy without empty tables of {file} failed SQLite's check, so it wasn't kept.";
        public static string FileInUse(string file) =>
            $"Can't replace {file}; it's probably open in another program, such as DB Browser. Close it there and run this again.";
        public static string NoWrappedYet(int newest, int asked) => $"The newest message is from {newest}: There is no Wrapped for {asked} yet.";

        // Parts of the program itself that are missing: only a broken build shows these.
        public const string CardDidntLoad = "The Wrapped card's SVG didn't load.";
        public static string FontMissing(string file) => $"The card font {file} is missing from the program.";
        public static string FontDidntLoad(string file) => $"The card font {file} didn't load.";
        public const string EmojiMissing = "The emoji images are missing from the program.";
    }

    /// <summary>A Wrapped's names and the words its files, cards and charts share.</summary>
    public static class Wrapped
    {
        /// <summary>"2026", or "All Time": "WhatsApp Wrapped All Time".</summary>
        public static string Name(bool allTime, int year) => allTime ? Files.AllTime : year.ToString(Culture);
        public static string Title(bool allTime, int year, string what) => $"{Files.Wrapped(Name(allTime, year))}: {what}";

        /// <summary>The small print under cards and charts.</summary>
        public static string Counted(string mine, bool oneChat, bool allTime, DateTime start, int year, DateTime lastDay, bool upToLastDay) =>
            $"Messages with text in {mine} 1-on-1 {(oneChat ? "chat" : "chats")} " +
            (allTime ? $"since {start.ToString(Dates.Long, Culture)}" : $"in {year.ToString(Culture)}") +
            (upToLastDay ? $", up to {lastDay.ToString(Dates.Long, Culture)}" : "") +
            ".";
        public static string MadeOn(string mine) =>
            $"Made locally on {mine} computer from {mine} own WhatsApp backup, using https://github.com/lotsofs/WhatsappWrappedGeneratorTool. Nothing was sent to third parties.";
    }

    /// <summary>The text file per contact (Wrapped.cs).</summary>
    public static class Txt
    {
        public static string Heading(bool allTime, int year, string name) => $"{Files.Wrapped(Wrapped.Name(allTime, year))}: {name}";
        public static string FromTo(DateTime from, DateTime to) =>
            $"(from {from.ToString(Dates.Long, Culture)} up to {to.ToString(Dates.Long, Culture)})";
        public static string UpTo(DateTime to) => $"(up to {to.ToString(Dates.Long, Culture)})";

        public const string KnownAs = "Known as:", Numbers = "Numbers:", PrivacyIds = "Privacy IDs:";
        public static string ShownAs(string id, string mask) => $"{id} (shown as {mask})";
        public const string NeverUsed = "never used";
        public static string LastUsed(DateTime last) => $"last used {last.ToString(Dates.Long, Culture)}";
        public static string Used(DateTime first, DateTime last) =>
            $"first used {first.ToString(Dates.Long, Culture)}, last used {last.ToString(Dates.Long, Culture)}";

        public static string MessagesWithText(long n) => $"Messages with text: {N0(n)}";
        public static string FirstMessage(DateTime day) => $"First message with text: {day.ToString(Dates.Long, Culture)}";
        public static string Compared(int year, long now, long before)
        {
            long diff = now - before;
            string change = before == 0 ? "new this year"
                          : diff > 0 ? $"{N0(diff)} more"
                          : diff < 0 ? $"{N0(-diff)} fewer"
                          : "the same";
            return $"Compared with {year - 1}: {change} ({N0(before)} in {year - 1})";
        }
        public static string Rank(int rank, int contacts) => $"Rank: #{N0(rank)} of {N0(contacts)} contacts";

        public static string SentBy(string name) => $"Sent by {name}:";
        public const string SentByMe = "Sent by me:";
        public const string NoMedia = "Media exchanged: none", MediaHeading = "Media exchanged:", Total = "total", MyColumn = "me";

        public const string Words = "Words:", AverageMessage = "average message", LongestMessage = "longest message";
        public static string WordCount(long n) => $"{N0(n)} {Plural(n, "word", "words")}";
        public static string AverageWords(double words) => $"{words.ToString("0.0", Culture)} words";
        public static string Longest(long words, DateTime at) => $"{WordCount(words)} ({at.ToString(Dates.Short, Culture)})";
        public static string TopEmoji(int n) => $"Top {n} emoji:";
        public static string Busiest(DateTime day, long n) =>
            $"Busiest day:     {day.ToString(Dates.Long, Culture)} ({N0(n)} {Plural(n, "message", "messages")})";
        public static string Streak(DateTime start, int days) => days == 1
            ? $"Longest streak:  1 day ({start.ToString(Dates.Long, Culture)}), both of you writing"
            : $"Longest streak:  {days} days in a row ({start.ToString(Dates.DayMonth, Culture)} - {start.AddDays(days - 1).ToString(Dates.Long, Culture)}), both of you writing";

        public const string PerYear = "Messages per year:", PerMonth = "Messages per month:", PerHour = "Messages per hour:";
        public static string Last(int n) => $"Last {n} messages:";
        public const string Me = "Me";

        // The kinds of messages with text, in the breakdown under the total.
        public const string KindText = "text messages", KindPhotoCaption = "photo captions", KindVideoCaption = "video captions",
            KindGifCaption = "GIF captions", KindFileCaption = "file captions", KindViewOncePhotoCaption = "view-once photo captions",
            KindViewOnceVideoCaption = "view-once video captions", KindContactCard = "contact cards", KindPoll = "polls",
            KindVideoNote = "video notes", KindOther = "other";

        // The kinds of media, in the media table.
        public const string MediaPhotos = "photos", MediaVideos = "videos", MediaAudio = "voice notes and audio",
            MediaStickers = "stickers", MediaGifs = "GIFs", MediaFiles = "files", MediaVideoNotes = "video notes",
            MediaViewOncePhotos = "view-once photos", MediaViewOnceVideos = "view-once videos";

        // What was sent, in brackets in the last messages: "[photo] caption".
        public const string SentPhoto = "photo", SentVideo = "video", SentAudio = "voice note or audio", SentGif = "GIF",
            SentFile = "file", SentViewOncePhoto = "view-once photo", SentViewOnceVideo = "view-once video", SentDeleted = "deleted";
        public static string SentFileNamed(string name) => $"file: {name}";
    }

    /// <summary>The picture card per contact, and the card of everyone (WrappedCard.cs).</summary>
    public static class Card
    {
        /// <summary>The headline, the names boxed in their colours.</summary>
        public const string Headline = "{them} and {me} exchanged";
        public const string EveryoneName = "Everyone";
        public static string Total(bool allTime, int year, int startYear) =>
            allTime ? $"{{n}} WhatsApp messages since {startYear}" : $"{{n}} WhatsApp messages in {year}";
        public const string ChattingSince = "Chatting since {date}";
        public const string Same = "The same as last year", More = "{n} more than last year :)", Fewer = "{n} fewer than last year :(";
        public static string Rank(string? myFirstName) =>
            myFirstName is null ? "Rank {rank} of all my contacts" : $"Rank {{rank}} of all {myFirstName}'s contacts";

        public const string WhoSent = "Distribution";
        public static string SentBy(string name) => $"Sent by {name}";
        public const string PerMonth = "Messages per month", PerHour = "Messages per hour of the day", PerWeekday = "Messages per weekday";
        /// <summary>A bar's tooltip: "March: 41 from Anna".</summary>
        public static string BarTip(string what, long n, string who) => $"{what}: {n} from {who}";
        public static string HourTip(int hour) => $"{hour:00}:00-{hour:00}:59";

        public const string Media = "Media sent", NoMediaYear = "None this year", NoMedia = "None", TotalColumn = "Total", OtherMedia = "Other";
        // The media table's rows; view-once photos and videos count as photos and videos.
        public const string Photos = "Photos", Videos = "Videos", VoiceNotes = "Voice notes", Stickers = "Stickers", Gifs = "GIFs",
            Files = "Files", VideoNotes = "Video notes";

        public const string TopEmoji = "Top emoji", NoEmoji = "None";
        public const string WordsPerMessage = "Words per message", LongestMessage = "Longest message";
        /// <summary>On the card of everyone, under the longest messages: whose chat they were in.</summary>
        public static string By(string name) => $"by {name}";
        public static string To(string name) => $"to {name}";

        public static string Busiest(long n) => $"Busiest day: {{date}}, {n} {Plural(n, "message", "messages")}";
        public const string Streak = "Longest streak: {days}, {when}";
        public static string Days(int days) => $"{days} {Plural(days, "day", "days")}";
        public const string NoStreak = "Longest streak: {none}", None = "None";
        /// <summary>The streak's dates: "3-9 Mar", "28 Feb - 4 Mar".</summary>
        public static string SameMonth(int startDay, string end) => $"{startDay}-{end}";
        public static string Range(string start, string end) => $"{start} - {end}";
    }

    /// <summary>The year charts (WrappedCharts.cs and a file per chart).</summary>
    public static class Charts
    {
        /// <summary>The small print's addition about hovering.</summary>
        public const string HoverLine = "Hover a line for more info.", HoverDot = "Hover a dot for more info.";
        public const string HoverDay = "Hover a day for more info.";
        public const string Play = "Open the SVG in a browser to watch it play.";
        public const string BarsLog = "Bars are on a logarithmic scale. ", LinesLog = "Lines are on a logarithmic scale. ";
        /// <summary>The title of a chart's twin on a logarithmic scale.</summary>
        public static string LogTitle(string title) => $"{title}, log scale";

        /// <summary>What the timeline, ranks, race and growth count, at the end of their subtitles.</summary>
        static string Cumulative(string mine, bool allTime) =>
            $"Messages with text in {mine} 1-on-1 chats, both ways, cumulative{(allTime ? "" : " from 1 January")}.";

        public static string TimelineTitle(bool allTime, int year, int startYear) =>
            allTime ? $"Messages per contact since {startYear}, day by day, cumulative" : $"Messages per contact in {year}, day by day";
        public static string TimelineSubtitle(bool allTime, string mine, int top) => (allTime
            ? $"In color everyone who was in the top 10 at the end of any month, in grey the rest of the all-time top {top}: "
            : $"In color everyone who was in the top 10 at the end of any week, in grey the rest of the year's top {top}: ") + Cumulative(mine, allTime);
        public static string TimelineTip(string name, long total, string day, int rank) => $"{name}: {total} to {day}, rank {rank}";
        public static string TimelinePointTip(string name, string day, long total, int rank) => $"{name}, to {day}: {total}, rank {rank}";

        public static string RanksTitle(bool allTime, int year, int startYear) =>
            allTime ? $"Top 10 since {startYear}, month by month" : $"Top 10 in {year}, week by week";
        public static string RanksSubtitle(bool allTime, string mine) => (allTime
            ? "Everyone who was in the top 10 at the end of any month, by rank: "
            : "Everyone who was in the top 10 at the end of any week, by rank: ") + Cumulative(mine, allTime);
        public static string RanksTies(bool allTime) => $"Ties go to the bigger {(allTime ? "all-time" : "year")} total.";
        public const string Below10 = "Below 10";
        public static string RanksTip(string name, int rank, string day, long total) => $"{name}: Rank {rank} on {day}, {total} messages";
        public static string RanksPointTip(string name, string day, int rank, long total) => $"{name}, to {day}: Rank {rank}, {total} messages";

        public static string RaceTitle(bool allTime, int year, int startYear) => allTime ? $"The race since {startYear}" : $"The race of {year}";
        public static string RaceSubtitle(bool allTime, string mine) => "The top 10 at the end of each day: " + Cumulative(mine, allTime);

        public static string GrowthTitle(bool allTime, int year, int startYear) => allTime ? $"How it all grew, since {startYear}" : $"How {year} grew";
        public static string GrowthSubtitle(bool allTime, string mine, int top) => (allTime
            ? $"The all-time top {top} and anyone else who was in the top 10 on some day, in their final order: "
            : $"The year's top {top} and anyone else who was in the top 10 on some day, in their year-end order: ") + Cumulative(mine, allTime);
        public static string GrowthExtras(int top) => $"Not in the top {top} at the end, but in the top 10 on some day:";
        public static string GrowthTip(string name, long total, int ledDays) =>
            $"{name}: {total}" + (ledDays > 0 ? $", in the lead on {ledDays} {Plural(ledDays, "day", "days")}" : "");
        /// <summary>A bar's count and that day's rank: "951 (1)".</summary>
        public static string GrowthValue(long total, int rank) => $"{total} ({rank})";
        /// <summary>The same in the browser's script, from its variables value and rank; rank is 0 before the first message.</summary>
        public const string GrowthValueJs = """Math.round(value) + (rank ? " (" + rank + ")" : "")""";

        public static string CalendarTitle(bool allTime, int year, string firstDay) => allTime ? $"Every day since {firstDay}" : $"Every day of {year}";
        public static string CalendarSubtitle(string mine) => $"How many messages with text each day, in {mine} 1-on-1 chats, both ways: Darker is more.";
        public const string Fewer = "Fewer", MoreKey = "More";
        public static string CalendarBusiest(string day, long n, int none) => $"Busiest: {day}, {n} messages. Days without any: {none}.";
        public static string CalendarTip(string day, long n) => $"{day}: {n} {Plural(n, "message", "messages")}";

        public static string PersonOfTheDayTitle(bool allTime, int year, string firstDay) =>
            allTime ? $"Person of the day, every day since {firstDay}" : $"Person of the day, every day of {year}";
        public static string PersonOfTheDaySubtitle(string mine) =>
            $"Each day in the color of who had the most messages with text in {mine} 1-on-1 chats that day, both ways. Colors as on the other charts.";
        public static string DayPersonTip(string day, string name, long theirs, long all) => $"{day}: {name}, {theirs} of {all} {Plural(all, "message", "messages")}";
        public static string DayNoMessages(string day) => $"{day}: no messages";
        public const string DaysLedKey = "Days on top:", AnyoneElse = "Anyone else", NoMessages = "No messages";
        public static string DaysLed(string name, int days) => $"{name} {days}";

        public static string YearsTitle(int year, int first, int previous, bool alone) =>
            alone ? $"{year}, the backup's first year" : first < previous ? $"{year} against {first}–{previous}" : $"{year} against {previous}";
        public static string YearsSubtitle(string mine, bool alone, bool previousMissing, int previous) =>
            $"Messages with text in {mine} 1-on-1 chats, both ways, added up day by day from 1 January, each year since the backup's first." +
            (alone ? " The backup has no earlier year to compare it with." : previousMissing ? $" The backup has no messages from {previous}." : "");
        public static string YearsSame(string day) => $"The same as on {day}";
        public static string YearsMore(string day) => $"{{n}} more than on {day} :)";
        public static string YearsFewer(string day) => $"{{n}} fewer than on {day} :(";
        public static string YearsTip(string year, long total) => $"{year}: {total}";
        public static string YearsPointTip(string year, string day, long total) => $"{year}, to {day}: {total}";
    }

    /// <summary>The page with every chart and card (WrappedPage.cs).</summary>
    public static class Page
    {
        public static string Title(bool allTime, int year) => Files.Wrapped(Wrapped.Name(allTime, year));
        public static string Intro(string mine) =>
            $"Every chart and card in this folder. Hover them for more info; the race plays by itself. {Wrapped.MadeOn(mine)}";
        public static string Charts(bool allTime, DateTime start) => allTime ? $"Since {start.ToString(Dates.Long, Culture)}" : "The year";
        public const string People = "People";
    }
}
