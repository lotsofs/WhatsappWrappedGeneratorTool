A poorly vibecoded abomination that analyzes WhatsApp message database and generates Wrapped-like images.

# WhatsApp Wrapped builder tool

I wanted to know some stats about my WhatsApp messages. But all existing tools require you to upload your chat messages AND their encryption key to some dodgy website.

Another issue was that WhatsApp only lets you export chats one by one. Fortunately, it is fairly easy to find the full message database in the Android file system, though decrypting it was another issue.

Then there's the data analysis part. Having a chat log or database of messages is only half the job. It needs to turn into short and concise data that is interesting.

This tool handles both: It decrypts the database, then turns it into human-readable charts and data, all on the local machine. Nothing is sent to the internet.

Unfortunately, it only works on Windows and only for backups made on Android.

## What you get

A Wrapped for each year, and one for all time: charts of who you talked to most, a card and a text file for each person, and a page with all of them. There are [examples](#examples) at the bottom of this page.

## What you need

- A 64-bit Windows PC. Nothing needs installing: the download contains everything it needs. Keep the `crypt15-decrypt` folder next to `WhatsAppAnalysis.exe`; it holds the decrypter. Only building it from the source takes the [.NET 8](https://dotnet.microsoft.com/download/dotnet/8.0) and [.NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) SDKs, and a clone with its submodule (`git clone --recursive`, or `git submodule update --init` afterwards).
- The backup in crypt15 format and its 64-digit encryption key. The program will guide you on where to find them.

## Getting the files off your Android phone

WhatsApp keeps changing its menus, and tries out different ones on different phones, so yours may be named or ordered a little differently or significantly differently. iPhone backups are a different format and can't be read.

1. **The 64-digit key:** WhatsApp → Settings → Storage and data → Chat backup → Backup settings → End-to-end encrypted backup → More options → 64-digit encryption key → **Generate your 64-digit key**. Write the key down: the program asks for it. Already using a 64-digit key: Just make a fresh backup with **Create backup now** on the Chat backup screen. Forgotten it: Reset the end-to-end encrypted backup and make a new key; that deletes your backups, but should not delete the chats on the phone.
2. **Copy the backup:** Once the backup is done, copy `Internal storage\Android\media\com.whatsapp\WhatsApp\Databases\msgstore.db.crypt15` to the PC, into the `input` folder next to `WhatsAppAnalysis.exe`. The dated `msgstore-YYYY-MM-DD.1.db.crypt15` files are older backups.
3. **Contact names (optional):** Without them, people show up as the name they set in WhatsApp, or their number. Export your address book: Contacts app → menu → Manage contacts → **Export contacts**, and put the `.vcf` file in the `input` folder too. Numbers are matched on their last nine digits, so it doesn't matter whether they're saved with or without the country code.

## How to run

Unzip the whole download first: running the exe from inside the zip doesn't work, because it needs the `crypt15-decrypt` folder next to it. Then double-click `WhatsAppAnalysis.exe`. It will guide you step by step from there. Windows may warn that it's from an unknown publisher, because the exe isn't signed: Choose "More info" and then "Run anyway".

## Licence

None yet: all rights reserved. The bundled emoji, flags and font keep their own licences, which are next to them in [src/WaTool/emoji](src/WaTool/emoji) and [src/WaTool/fonts](src/WaTool/fonts).

## Credits

Decryption: [crypt15-decrypt](https://github.com/lotsofs/crypt15-decrypt), under the MIT licence.

Emoji images: [Noto Emoji](https://github.com/googlefonts/noto-emoji) by Google.

Flags: from Noto Emoji's region-flags set, in the public domain.

Cards' font: [Fredoka](https://github.com/hafontia/Fredoka-One) by The Fredoka Project Authors, cut from the variable font in google/fonts with fontTools down to Latin characters, as TTF for the PNG and WOFF2 inside each SVG.

## Examples

These two are from a real Wrapped, with every name changed.

A person's card:

<img src="docs/examples/Alice.svg" alt="Card for one person" width="420">

The timeline: messages with text in each 1-on-1 chat, added up over the year.

![Timeline of the year's messages per person](docs/examples/Timeline.svg)
