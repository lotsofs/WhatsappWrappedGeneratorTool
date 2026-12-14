-- Labels for msgstore.db's message.message_type codes.
-- Each label was checked against signals in a real backup (MIME types, the table a code's rows link to),
-- not guessed from the number. Codes missing here show as 'other (N)' in messages.type; see docs/TODO.md.
CREATE TABLE message_types (
  code  INTEGER PRIMARY KEY,
  label TEXT NOT NULL
);

INSERT INTO message_types (code, label) VALUES
  (0,  'text'),
  (1,  'image'),
  (2,  'audio'),             -- voice notes and audio files
  (3,  'video'),
  (4,  'contact card'),
  (5,  'location'),
  (7,  'system'),            -- "X joined", "messages are end-to-end encrypted", ...
  (9,  'document'),
  (13, 'gif'),
  (14, 'contact cards'),     -- several contacts in one message
  (15, 'deleted'),           -- deleted by the sender
  (16, 'live location'),
  (20, 'sticker'),
  (28, 'video note'),        -- round video message
  (42, 'view-once image'),
  (43, 'view-once video'),
  (64, 'deleted by admin'),
  (66, 'poll'),
  (90, 'call'),              -- call notice in the chat (details are in calls)
  (99, 'album');             -- header of photos and videos sent together (rows in message_album); no text of
                             -- its own, the items are image and video messages with messages.album_id set
