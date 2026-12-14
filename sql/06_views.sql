-- Views to start from. They read the tables above, so they stay correct after a rebuild.

-- Every message with its chat and sender spelled out.
CREATE VIEW v_messages AS
SELECT m.id,
       m.sent_at,
       m.sent_at_ms,
       m.chat_id,
       c.name AS chat_name,
       c.kind AS chat_kind,
       m.from_me,
       m.sender_id,
       CASE WHEN m.from_me = 1 THEN 'Me' ELSE s.name END AS sender_name,
       m.type,
       m.text,
       m.reply_to_id,
       m.starred,
       m.edited,
       m.deleted,
       m.media_mime,
       m.media_bytes,
       m.media_seconds
FROM messages m
LEFT JOIN chats c ON c.id = m.chat_id
LEFT JOIN contacts s ON s.id = m.sender_id;

-- Messages per chat per day (system messages left out).
CREATE VIEW v_daily AS
SELECT date(m.sent_at) AS day,
       m.chat_id,
       c.name AS chat_name,
       c.kind AS chat_kind,
       COUNT(*) AS messages,
       SUM(m.from_me) AS sent,
       COUNT(*) - SUM(m.from_me) AS received
FROM messages m
LEFT JOIN chats c ON c.id = m.chat_id
WHERE m.sent_at IS NOT NULL AND m.type <> 'system'
GROUP BY 1, 2;
