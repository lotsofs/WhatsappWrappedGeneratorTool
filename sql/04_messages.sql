-- messages: every row of msgstore.db's message table.

-- Replies: a quoted message is stored by its key, so look the key up in the chat it came from.
CREATE TEMP TABLE msg_key AS SELECT chat_row_id, key_id, _id FROM ms.message WHERE key_id IS NOT NULL;
CREATE INDEX temp.msg_key_lookup ON msg_key (chat_row_id, key_id);

CREATE TEMP TABLE replies AS
SELECT mq.message_row_id AS id, MIN(k._id) AS reply_to_id
FROM ms.message_quoted mq
JOIN temp.msg_key k
  ON k.key_id = mq.key_id
 AND k.chat_row_id = CASE WHEN mq.parent_message_chat_row_id > 0 THEN mq.parent_message_chat_row_id ELSE mq.chat_row_id END
GROUP BY 1;
CREATE UNIQUE INDEX temp.replies_id ON replies (id);

-- Photos and videos sent together: each is its own image or video message, tied to an album header (type 99) by
-- message_association type 2. Types 7, 11 and 12 tie a photo or video to a second copy of itself: same chat and
-- sender, seconds to minutes later, a much bigger file, and the same caption. Most likely the HD version.
CREATE TEMP TABLE album_of AS
SELECT child_message_row_id AS id, MIN(parent_message_row_id) AS album_id
FROM ms.message_association WHERE association_type = 2 GROUP BY 1;
CREATE UNIQUE INDEX temp.album_of_id ON album_of (id);

CREATE TEMP TABLE copy_of AS
SELECT child_message_row_id AS id, MIN(parent_message_row_id) AS copy_of_id
FROM ms.message_association WHERE association_type IN (7, 11, 12) GROUP BY 1;
CREATE UNIQUE INDEX temp.copy_of_id ON copy_of (id);

CREATE TABLE messages (
  id            INTEGER PRIMARY KEY,
  chat_id       INTEGER,            -- chats.id; NULL for the few rows whose chat is gone
  sender_id     INTEGER,            -- contacts.id; NULL when from_me = 1, or the sender is unknown
  from_me       INTEGER NOT NULL,
  sent_at       TEXT,               -- local time, 'YYYY-MM-DD HH:MM:SS'
  sent_at_ms    INTEGER,            -- Unix time in milliseconds, for exact gaps
  type          TEXT NOT NULL,      -- see message_types; 'other (N)' for unlabelled codes
  text          TEXT,               -- the text, or the caption of media; never a document's file name (see media_name)
  starred       INTEGER NOT NULL,
  edited        INTEGER NOT NULL,
  deleted       INTEGER NOT NULL,
  reply_to_id   INTEGER,            -- messages.id of the quoted message, if it's still in the backup
  media_mime    TEXT,
  media_name    TEXT,               -- file name, as sent (documents)
  media_bytes   INTEGER,
  media_seconds INTEGER,            -- length of audio and video
  album_id      INTEGER,            -- for a photo or video sent with others, messages.id of the album header
  copy_of_id    INTEGER             -- for a second copy of a photo or video (most likely the HD version, with the
                                    -- same caption), messages.id of the first; skip these when counting
);

INSERT INTO messages
SELECT m._id,
       c.id,
       CASE WHEN m.from_me = 1 THEN NULL
            ELSE COALESCE(sj.contact_id, CASE WHEN c.kind = 'individual' THEN c.contact_id END) END,
       COALESCE(m.from_me, 0),
       CASE WHEN m.timestamp > 0 THEN datetime(m.timestamp / 1000, 'unixepoch', 'localtime') END,
       CASE WHEN m.timestamp > 0 THEN m.timestamp END,
       COALESCE(t.label, 'other (' || IFNULL(m.message_type, '?') || ')'),
       CASE WHEN m.message_type = 9 AND m.text_data = mm.media_name THEN NULL ELSE NULLIF(m.text_data, '') END,
       COALESCE(m.starred, 0),
       EXISTS (SELECT 1 FROM ms.message_edit_info e WHERE e.message_row_id = m._id),
       IFNULL(m.message_type IN (15, 64), 0) OR EXISTS (SELECT 1 FROM ms.message_revoked r WHERE r.message_row_id = m._id),
       rp.reply_to_id,
       mm.mime_type,
       NULLIF(mm.media_name, ''),
       mm.file_size,
       NULLIF(mm.media_duration, 0),
       al.album_id,
       cp.copy_of_id
FROM ms.message m
LEFT JOIN chats c ON c.id = m.chat_row_id
LEFT JOIN temp.jid_contact sj ON sj.jid_row_id = m.sender_jid_row_id
LEFT JOIN message_types t ON t.code = m.message_type
LEFT JOIN ms.message_media mm ON mm.message_row_id = m._id
LEFT JOIN temp.replies rp ON rp.id = m._id
LEFT JOIN temp.album_of al ON al.id = m._id
LEFT JOIN temp.copy_of cp ON cp.id = m._id;

CREATE INDEX messages_chat ON messages (chat_id, sent_at_ms);
CREATE INDEX messages_sender ON messages (sender_id);
CREATE INDEX messages_time ON messages (sent_at_ms);
