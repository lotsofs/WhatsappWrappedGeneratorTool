-- contacts: one row per person.
-- msgstore.db knows a person by a phone-number JID (31612345678@s.whatsapp.net), by one or more
-- privacy JIDs (...@lid), or both. ms.jid_map links a privacy JID to its phone JID where WhatsApp knows it,
-- so both land on the same contact. A privacy JID with no phone number becomes a contact of its own.
-- Someone who used WhatsApp's change-number feature has an old and a new JID; the recorded change merges them.

-- The phone number of each privacy ID. ms.jid has a row per device of a person, and jid_map links only one of a
-- privacy ID's rows (many privacy IDs have device rows it doesn't link), so the number is
-- looked up per privacy ID, not per row.
CREATE TEMP TABLE lid_phone AS
SELECT l.user AS lid, MAX(p.user) AS phone
FROM ms.jid l
JOIN ms.jid_map map ON map.lid_row_id = l._id
JOIN ms.jid p ON p._id = map.jid_row_id AND p.server = 's.whatsapp.net'
WHERE l.server = 'lid'
GROUP BY l.user;

-- Every person-like JID with the phone number it resolves to, and its key: the number, else the privacy ID.
CREATE TEMP TABLE jid_person AS
SELECT jid_row_id, phone, lid, COALESCE(phone, 'lid:' || lid) AS key
FROM (SELECT j._id AS jid_row_id,
             CASE WHEN j.server = 's.whatsapp.net' THEN j.user ELSE lp.phone END AS phone,
             CASE WHEN j.server = 'lid' THEN j.user END AS lid
      FROM ms.jid j
      LEFT JOIN temp.lid_phone lp ON j.server = 'lid' AND lp.lid = j.user
      WHERE j.server IN ('s.whatsapp.net', 'lid'));
CREATE INDEX temp.jid_person_jid ON jid_person (jid_row_id);

-- Recorded number changes, as key -> key, with the time of the notice. The notice is in every chat that saw it,
-- so the same change has several rows.
CREATE TEMP TABLE key_change AS
SELECT po.key AS old_key, pn.key AS new_key, MAX(COALESCE(m.timestamp, 0)) AS ts
FROM ms.message_system_number_change x
JOIN ms.message m ON m._id = x.message_row_id
JOIN temp.jid_person po ON po.jid_row_id = x.old_jid_row_id
JOIN temp.jid_person pn ON pn.jid_row_id = x.new_jid_row_id
WHERE po.key <> pn.key
GROUP BY po.key, pn.key;

-- Keys linked by changes, in any order or direction (A -> B -> C, or back and forth), are one person. Their key
-- becomes the new key of the group's latest change: the number they use now.
CREATE TEMP TABLE key_group AS
WITH RECURSIVE
  edge (a, b) AS (SELECT old_key, new_key FROM temp.key_change UNION SELECT new_key, old_key FROM temp.key_change),
  reach (start_key, key) AS (SELECT a, a FROM edge UNION SELECT r.start_key, e.b FROM reach r JOIN edge e ON e.a = r.key)
SELECT start_key, MIN(key) AS group_key FROM reach GROUP BY start_key;

CREATE TEMP TABLE key_final AS
SELECT g.start_key, latest.new_key AS final_key
FROM temp.key_group g
JOIN (SELECT group_key, new_key
      FROM (SELECT kg.group_key, c.new_key,
                   ROW_NUMBER() OVER (PARTITION BY kg.group_key ORDER BY c.ts DESC, c.new_key) AS rn
            FROM temp.key_change c JOIN temp.key_group kg ON kg.start_key = c.old_key)
      WHERE rn = 1) latest ON latest.group_key = g.group_key;

CREATE TEMP TABLE jid_final AS
SELECT jp.jid_row_id, jp.phone, COALESCE(kf.final_key, jp.key) AS person_key
FROM temp.jid_person jp
LEFT JOIN temp.key_final kf ON kf.start_key = jp.key;

-- One row per person; the phone is the newest number (the final key, when that is a number).
CREATE TEMP TABLE person AS
SELECT ROW_NUMBER() OVER (ORDER BY person_key) AS id, person_key,
       CASE WHEN person_key NOT LIKE 'lid:%' THEN person_key ELSE MAX(phone) END AS phone
FROM temp.jid_final
GROUP BY person_key;

-- JID row -> contact; used by the later scripts.
CREATE TEMP TABLE jid_contact AS
SELECT jf.jid_row_id, p.id AS contact_id
FROM temp.jid_final jf
JOIN temp.person p ON p.person_key = jf.person_key;
CREATE UNIQUE INDEX temp.jid_contact_jid ON jid_contact (jid_row_id);

-- Every number of a person, old ones included.
CREATE TEMP TABLE person_phone AS
SELECT DISTINCT jc.contact_id AS person_id, jp.phone
FROM temp.jid_contact jc JOIN temp.jid_person jp ON jp.jid_row_id = jc.jid_row_id
WHERE jp.phone IS NOT NULL;

-- Names, best first: your address book (wa.db, else the .vcf), then the name people set for themselves.
CREATE TEMP TABLE wa_names AS
SELECT substr(jid, 1, instr(jid, '@') - 1) AS phone,
       MAX(NULLIF(TRIM(display_name), '')) AS book_name,
       MAX(NULLIF(TRIM(wa_name), '')) AS own_name
FROM wa.wa_contacts
WHERE jid LIKE '%@s.whatsapp.net'
GROUP BY 1;

CREATE TEMP TABLE vcard_names AS
SELECT phone_key, MIN(name) AS name FROM temp.vcard GROUP BY 1;   -- matched on the last 9 digits

-- Per person, from any of their numbers; the newest number's name first.
CREATE TEMP TABLE person_names AS
SELECT p.id,
       COALESCE(MAX(CASE WHEN pp.phone = p.phone THEN w.book_name END), MAX(w.book_name)) AS book_name,
       COALESCE(MIN(CASE WHEN pp.phone = p.phone THEN v.name END), MIN(v.name)) AS vcard_name,
       COALESCE(MAX(CASE WHEN pp.phone = p.phone THEN w.own_name END), MAX(w.own_name)) AS own_name
FROM temp.person p
LEFT JOIN temp.person_phone pp ON pp.person_id = p.id
LEFT JOIN temp.wa_names w ON w.phone = pp.phone
LEFT JOIN temp.vcard_names v ON v.phone_key = substr(pp.phone, -9)
GROUP BY p.id;

-- lid_display_name can hold a masked number instead of a name, such as "+1∙∙∙∙∙∙∙∙33" (country code and last two
-- digits), often for every row. A mask is used only when no number is known.
CREATE TEMP TABLE lid_names AS
SELECT jc.contact_id,
       MAX(CASE WHEN l.display_name NOT LIKE '%∙%' THEN NULLIF(TRIM(l.display_name), '') END) AS own_name,
       MAX(CASE WHEN l.display_name LIKE '%∙%' THEN TRIM(l.display_name) END) AS masked
FROM ms.lid_display_name l
JOIN temp.jid_contact jc ON jc.jid_row_id = l.lid_row_id
GROUP BY 1;

CREATE TABLE contacts (
  id          INTEGER PRIMARY KEY,
  phone       TEXT,            -- international number, digits only (the newest, after a number change);
                               -- NULL if only a privacy ID is known
  name        TEXT NOT NULL,
  name_source TEXT NOT NULL,   -- 'contacts' (wa.db), 'vcard', 'whatsapp name' (set by the person), 'phone',
                               -- 'masked number' (only country code and last digits known), 'unknown'
  first_name  TEXT,            -- given and family name from the .vcf's N field, when the name came from the .vcf;
  last_name   TEXT             -- without middle names, prefixes and suffixes
);

INSERT INTO contacts (id, phone, name, name_source)
SELECT p.id,
       p.phone,
       COALESCE(n.book_name, n.vcard_name, n.own_name, l.own_name, '+' || p.phone, l.masked, 'unknown'),
       CASE WHEN n.book_name IS NOT NULL THEN 'contacts'
            WHEN n.vcard_name IS NOT NULL THEN 'vcard'
            WHEN COALESCE(n.own_name, l.own_name) IS NOT NULL THEN 'whatsapp name'
            WHEN p.phone IS NOT NULL THEN 'phone'
            WHEN l.masked IS NOT NULL THEN 'masked number'
            ELSE 'unknown' END
FROM temp.person p
LEFT JOIN temp.person_names n ON n.id = p.id
LEFT JOIN temp.lid_names l ON l.contact_id = p.id;

-- The .vcf card the name came from: one with that name on one of the person's numbers.
UPDATE contacts SET (first_name, last_name) = (
  SELECT v.given, v.family
  FROM temp.person_phone pp JOIN temp.vcard v ON v.phone_key = substr(pp.phone, -9)
  WHERE pp.person_id = contacts.id AND v.name = contacts.name AND COALESCE(v.given, v.family) IS NOT NULL LIMIT 1)
WHERE name_source = 'vcard';

CREATE INDEX contacts_phone ON contacts (phone);

-- contact_names: every name a person is known by, from all their numbers and IDs, not just the one chosen above.
CREATE TABLE contact_names (
  contact_id INTEGER NOT NULL,  -- contacts.id
  name       TEXT NOT NULL,
  source     TEXT NOT NULL      -- 'contacts', 'vcard', 'whatsapp name' or 'masked number', as in contacts.name_source
);

INSERT INTO contact_names (contact_id, name, source)
SELECT DISTINCT contact_id, name, source FROM (
  SELECT pp.person_id AS contact_id, w.book_name AS name, 'contacts' AS source
  FROM temp.person_phone pp JOIN temp.wa_names w ON w.phone = pp.phone WHERE w.book_name IS NOT NULL
  UNION ALL
  SELECT pp.person_id, TRIM(v.name), 'vcard'
  FROM temp.person_phone pp JOIN temp.vcard v ON v.phone_key = substr(pp.phone, -9) WHERE NULLIF(TRIM(v.name), '') IS NOT NULL
  UNION ALL
  SELECT pp.person_id, w.own_name, 'whatsapp name'
  FROM temp.person_phone pp JOIN temp.wa_names w ON w.phone = pp.phone WHERE w.own_name IS NOT NULL
  UNION ALL
  SELECT jc.contact_id, TRIM(l.display_name), CASE WHEN l.display_name LIKE '%∙%' THEN 'masked number' ELSE 'whatsapp name' END
  FROM ms.lid_display_name l JOIN temp.jid_contact jc ON jc.jid_row_id = l.lid_row_id
  WHERE NULLIF(TRIM(l.display_name), '') IS NOT NULL
);

CREATE INDEX contact_names_contact ON contact_names (contact_id);
