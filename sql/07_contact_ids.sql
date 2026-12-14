-- contact_ids: every WhatsApp ID a person is known by, one row each.
-- A person writes from their phone-number ID (<number>@s.whatsapp.net), from one or more privacy IDs (<digits>@lid),
-- or both; 02_contacts.sql merges them into one contact. This table shows which IDs each contact uses, and how much.

-- Messages they sent in groups, per sender ID. Times of 0 or less (unset) are left out of first and last.
CREATE TEMP TABLE group_sent AS
SELECT m.sender_jid_row_id AS jid_row_id, COUNT(*) AS n,
       MIN(CASE WHEN m.timestamp > 0 THEN m.timestamp END) AS first_ms,
       MAX(CASE WHEN m.timestamp > 0 THEN m.timestamp END) AS last_ms
FROM ms.message m
JOIN chats g ON g.id = m.chat_row_id AND g.kind = 'group'
WHERE m.from_me = 0 AND m.sender_jid_row_id IS NOT NULL
GROUP BY 1;

-- Messages per chat, both directions.
CREATE TEMP TABLE chat_counts AS
SELECT chat_id, COUNT(*) AS n,
       MIN(CASE WHEN sent_at_ms > 0 THEN sent_at_ms END) AS first_ms,
       MAX(CASE WHEN sent_at_ms > 0 THEN sent_at_ms END) AS last_ms
FROM messages
WHERE chat_id IS NOT NULL
GROUP BY 1;

-- The masked number WhatsApp shows for a privacy ID, such as "+1∙∙∙∙∙∙∙∙33", per JID row.
CREATE TEMP TABLE lid_mask AS
SELECT lid_row_id AS jid_row_id, MAX(TRIM(display_name)) AS mask
FROM ms.lid_display_name
WHERE display_name LIKE '%∙%'
GROUP BY 1;

CREATE TABLE contact_ids (
  contact_id     INTEGER NOT NULL,  -- contacts.id
  kind           TEXT NOT NULL,     -- 'phone' or 'privacy id'
  jid            TEXT NOT NULL,     -- as WhatsApp writes it: <number>@s.whatsapp.net or <digits>@lid
  masked_number  TEXT,              -- for a privacy ID, the masked number WhatsApp shows for it, if any
  chat_id        INTEGER,           -- the 1-on-1 chat on this ID, if any
  chat_messages  INTEGER NOT NULL,  -- messages in that chat, both directions
  group_messages INTEGER NOT NULL,  -- messages they sent in groups from this ID
  first_used_at  TEXT,              -- oldest of those messages, local time; NULL if none
  last_used_at   TEXT               -- newest of those messages, local time; NULL if none
);

-- ms.jid has a row per device of a person (same user and server, another device number); they are added up here,
-- so each ID appears once per contact. A two-argument MIN or MAX is NULL when either side is, hence the COALESCEs.
INSERT INTO contact_ids (contact_id, kind, jid, masked_number, chat_id, chat_messages, group_messages,
                         first_used_at, last_used_at)
SELECT jc.contact_id,
       CASE j.server WHEN 's.whatsapp.net' THEN 'phone' ELSE 'privacy id' END,
       j.user || '@' || j.server,
       MAX(lm.mask),
       MAX(ch.id),
       COALESCE(SUM(cc.n), 0),
       COALESCE(SUM(gs.n), 0),
       datetime(MIN(MIN(COALESCE(cc.first_ms, gs.first_ms), COALESCE(gs.first_ms, cc.first_ms))) / 1000,
                'unixepoch', 'localtime'),
       datetime(MAX(MAX(COALESCE(cc.last_ms, gs.last_ms), COALESCE(gs.last_ms, cc.last_ms))) / 1000,
                'unixepoch', 'localtime')
FROM temp.jid_contact jc
JOIN ms.jid j ON j._id = jc.jid_row_id
LEFT JOIN ms.chat mc ON mc.jid_row_id = j._id
LEFT JOIN chats ch ON ch.id = mc._id AND ch.kind = 'individual'
LEFT JOIN temp.chat_counts cc ON cc.chat_id = ch.id
LEFT JOIN temp.group_sent gs ON gs.jid_row_id = j._id
LEFT JOIN temp.lid_mask lm ON lm.jid_row_id = j._id
GROUP BY jc.contact_id, j.server, j.user;

CREATE INDEX contact_ids_contact ON contact_ids (contact_id);
