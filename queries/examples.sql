-- Starter queries for analysis.db. Open the file in DB Browser for SQLite (Execute SQL tab) and run one
-- at a time, or in DuckDB:  INSTALL sqlite; LOAD sqlite; ATTACH 'output/analysis.db' AS wa (TYPE sqlite); USE wa;
-- Times are local time on the PC that ran the build.

-- Messages per year, sent and received (system messages left out).
SELECT substr(sent_at, 1, 4) AS year, COUNT(*) AS messages, SUM(from_me) AS sent, COUNT(*) - SUM(from_me) AS received
FROM messages
WHERE sent_at IS NOT NULL AND type <> 'system'
GROUP BY 1 ORDER BY 1;

-- Busiest hours of the day.
SELECT CAST(strftime('%H', sent_at) AS INTEGER) AS hour, COUNT(*) AS messages
FROM messages
WHERE sent_at IS NOT NULL AND type <> 'system'
GROUP BY 1 ORDER BY 1;

-- Busiest weekdays (0 = Sunday).
SELECT CAST(strftime('%w', sent_at) AS INTEGER) AS weekday, COUNT(*) AS messages
FROM messages
WHERE sent_at IS NOT NULL AND type <> 'system'
GROUP BY 1 ORDER BY 1;

-- The 20 chats with the most messages.
SELECT c.name, c.kind, COUNT(*) AS messages, SUM(m.from_me) AS sent, MIN(date(m.sent_at)) AS first, MAX(date(m.sent_at)) AS last
FROM messages m JOIN chats c ON c.id = m.chat_id
WHERE m.type <> 'system'
GROUP BY m.chat_id ORDER BY messages DESC LIMIT 20;

-- Who writes the most in group chats.
SELECT s.name, COUNT(*) AS messages, COUNT(DISTINCT m.chat_id) AS groups
FROM messages m JOIN chats c ON c.id = m.chat_id JOIN contacts s ON s.id = m.sender_id
WHERE c.kind = 'group' AND m.type <> 'system'
GROUP BY m.sender_id ORDER BY messages DESC LIMIT 20;

-- Which WhatsApp IDs each person uses: their phone number, a privacy ID (@lid), or both,
-- and how many messages came through each.
SELECT s.name,
       GROUP_CONCAT(DISTINCT i.kind) AS uses,
       SUM(CASE WHEN i.kind = 'phone' THEN i.chat_messages + i.group_messages ELSE 0 END) AS via_phone,
       SUM(CASE WHEN i.kind = 'privacy id' THEN i.chat_messages + i.group_messages ELSE 0 END) AS via_privacy_id,
       MAX(i.last_used_at) AS last_used
FROM contact_ids i JOIN contacts s ON s.id = i.contact_id
GROUP BY i.contact_id ORDER BY via_phone + via_privacy_id DESC;

-- What kind of messages you send and receive.
SELECT type, COUNT(*) AS messages, SUM(from_me) AS sent
FROM messages GROUP BY 1 ORDER BY 2 DESC;

-- Your most used reactions.
SELECT emoji, COUNT(*) AS times FROM reactions WHERE from_me = 1 GROUP BY 1 ORDER BY 2 DESC LIMIT 15;

-- Median reply time per individual chat: from their message to your next message, within 24 hours.
WITH ordered AS (
  SELECT m.chat_id, m.from_me, m.sent_at_ms,
         LAG(m.from_me) OVER w AS prev_from_me, LAG(m.sent_at_ms) OVER w AS prev_ms
  FROM messages m JOIN chats c ON c.id = m.chat_id
  WHERE c.kind = 'individual' AND m.type <> 'system' AND m.sent_at_ms IS NOT NULL
  WINDOW w AS (PARTITION BY m.chat_id ORDER BY m.sent_at_ms)
), gaps AS (
  SELECT chat_id, (sent_at_ms - prev_ms) / 60000.0 AS minutes
  FROM ordered
  WHERE from_me = 1 AND prev_from_me = 0 AND sent_at_ms - prev_ms < 86400000
), ranked AS (
  SELECT chat_id, minutes,
         ROW_NUMBER() OVER (PARTITION BY chat_id ORDER BY minutes) AS r, COUNT(*) OVER (PARTITION BY chat_id) AS n
  FROM gaps
)
SELECT c.name, ROUND(minutes, 1) AS median_minutes, n AS replies
FROM ranked JOIN chats c ON c.id = ranked.chat_id
WHERE r = (n + 1) / 2 AND n >= 20
ORDER BY median_minutes;

-- Search your messages (case-insensitive for plain letters).
SELECT sent_at, chat_name, sender_name, text FROM v_messages WHERE text LIKE '%birthday%' ORDER BY sent_at;
