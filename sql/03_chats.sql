-- chats: one row per conversation.
CREATE TABLE chats (
  id         INTEGER PRIMARY KEY,
  kind       TEXT NOT NULL,   -- 'individual', 'group', 'channel', 'status', 'broadcast' or 'other'
  name       TEXT NOT NULL,   -- group subject, channel name, or the other person's name
  contact_id INTEGER,         -- the other person, for individual chats
  created_at TEXT,            -- local time; NULL if unknown
  archived   INTEGER NOT NULL,
  hidden     INTEGER NOT NULL
);

INSERT INTO chats (id, kind, name, contact_id, created_at, archived, hidden)
SELECT ch._id,
       CASE WHEN j.server IN ('s.whatsapp.net', 'lid') THEN 'individual'
            WHEN j.server = 'g.us' THEN 'group'
            WHEN j.server = 'newsletter' THEN 'channel'
            WHEN j.server = 'broadcast' AND j.user = 'status' THEN 'status'
            WHEN j.server = 'broadcast' THEN 'broadcast'
            ELSE 'other' END,
       COALESCE(NULLIF(TRIM(ch.subject), ''), NULLIF(TRIM(nl.name), ''), c.name,
                CASE WHEN j.server = 'broadcast' AND j.user = 'status' THEN 'Status'
                     WHEN j.server = 'broadcast' THEN 'Broadcast list'
                     WHEN j.server = 'g.us' THEN 'Unnamed group'
                     WHEN j.server = 'newsletter' THEN 'Unnamed channel'
                     ELSE 'Other' END),
       jc.contact_id,
       CASE WHEN ch.created_timestamp > 0 THEN datetime(ch.created_timestamp / 1000, 'unixepoch', 'localtime') END,
       COALESCE(ch.archived, 0),
       COALESCE(ch.hidden, 0)
FROM ms.chat ch
LEFT JOIN ms.jid j ON j._id = ch.jid_row_id
LEFT JOIN ms.newsletter nl ON nl.chat_row_id = ch._id   -- channel names, when the backup has them
LEFT JOIN temp.jid_contact jc ON jc.jid_row_id = ch.jid_row_id
LEFT JOIN contacts c ON c.id = jc.contact_id;
