-- reactions: emoji reactions to messages (removed reactions are left out).
CREATE TABLE reactions (
  message_id     INTEGER,           -- messages.id reacted to
  sender_id      INTEGER,           -- contacts.id; NULL when from_me = 1
  from_me        INTEGER NOT NULL,
  emoji          TEXT NOT NULL,
  reacted_at     TEXT,              -- local time
  reacted_at_ms  INTEGER
);

INSERT INTO reactions
SELECT a.parent_message_row_id,
       CASE WHEN a.from_me = 1 THEN NULL
            ELSE COALESCE(jc.contact_id, CASE WHEN c.kind = 'individual' THEN c.contact_id END) END,
       COALESCE(a.from_me, 0),
       r.reaction,
       CASE WHEN a.timestamp > 0 THEN datetime(a.timestamp / 1000, 'unixepoch', 'localtime') END,
       CASE WHEN a.timestamp > 0 THEN a.timestamp END
FROM ms.message_add_on a
JOIN ms.message_add_on_reaction r ON r.message_add_on_row_id = a._id
LEFT JOIN chats c ON c.id = a.chat_row_id
LEFT JOIN temp.jid_contact jc ON jc.jid_row_id = a.sender_jid_row_id
WHERE r.reaction IS NOT NULL AND r.reaction <> '';

CREATE INDEX reactions_message ON reactions (message_id);

-- calls: voice and video calls from the call log.
CREATE TABLE calls (
  id            INTEGER PRIMARY KEY,
  contact_id    INTEGER,            -- the other person (for a group call: who it was with or from)
  group_chat_id INTEGER,            -- chats.id, for group calls
  from_me       INTEGER NOT NULL,
  video         INTEGER NOT NULL,
  started_at    TEXT,               -- local time
  started_at_ms INTEGER,
  duration_s    INTEGER NOT NULL,   -- 0 when not answered
  result_code   INTEGER             -- WhatsApp's raw call_result code; meanings aren't documented
);

INSERT INTO calls
SELECT cl._id,
       jc.contact_id,
       gc._id,
       COALESCE(cl.from_me, 0),
       COALESCE(cl.video_call, 0),
       CASE WHEN cl.timestamp > 0 THEN datetime(cl.timestamp / 1000, 'unixepoch', 'localtime') END,
       CASE WHEN cl.timestamp > 0 THEN cl.timestamp END,
       COALESCE(cl.duration, 0),
       cl.call_result
FROM ms.call_log cl
LEFT JOIN temp.jid_contact jc ON jc.jid_row_id = cl.jid_row_id
LEFT JOIN ms.chat gc ON cl.group_jid_row_id > 0 AND gc.jid_row_id = cl.group_jid_row_id;
