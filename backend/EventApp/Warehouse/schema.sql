CREATE SCHEMA IF NOT EXISTS staging;
CREATE SCHEMA IF NOT EXISTS dw;
CREATE SCHEMA IF NOT EXISTS mart;

CREATE TABLE IF NOT EXISTS staging.batch (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    observed_at timestamptz NOT NULL,
    loaded_at timestamptz NOT NULL DEFAULT clock_timestamp(),
    event_count integer NOT NULL,
    registration_count integer NOT NULL
);
CREATE TABLE IF NOT EXISTS dw.dim_date (
    date_key date PRIMARY KEY, year integer NOT NULL, quarter integer NOT NULL, month integer NOT NULL, day integer NOT NULL
);
CREATE TABLE IF NOT EXISTS dw.dim_status (status_key integer PRIMARY KEY, name text NOT NULL);
INSERT INTO dw.dim_status VALUES (0,'Pending'),(1,'Approved'),(2,'Rejected'),(3,'Cancelled') ON CONFLICT DO NOTHING;
CREATE TABLE IF NOT EXISTS dw.dim_participant (
    participant_key bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, source_id uuid NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS dw.dim_event (
    event_key bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    source_id uuid NOT NULL, title text NOT NULL, category text NOT NULL, format text NOT NULL,
    location text NOT NULL, organizer_id uuid, venue_id uuid, event_at timestamptz NOT NULL,
    archived_at timestamptz, valid_from timestamptz NOT NULL, valid_to timestamptz,
    CHECK(valid_to IS NULL OR valid_to >= valid_from)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_dim_event_current ON dw.dim_event(source_id) WHERE valid_to IS NULL;
CREATE TABLE IF NOT EXISTS dw.fact_registration (
    registration_id uuid PRIMARY KEY, event_key bigint NOT NULL REFERENCES dw.dim_event,
    participant_key bigint NOT NULL REFERENCES dw.dim_participant,
    status_key integer NOT NULL REFERENCES dw.dim_status,
    date_key date NOT NULL REFERENCES dw.dim_date, created_at timestamptz NOT NULL, updated_at timestamptz NOT NULL,
    registration_count integer NOT NULL DEFAULT 1 CHECK(registration_count = 1)
);
CREATE TABLE IF NOT EXISTS dw.fact_status_change (
    source_id bigint PRIMARY KEY, registration_id uuid NOT NULL REFERENCES dw.fact_registration,
    event_key bigint NOT NULL REFERENCES dw.dim_event,
    date_key date NOT NULL REFERENCES dw.dim_date, previous_status integer REFERENCES dw.dim_status,
    status_key integer NOT NULL REFERENCES dw.dim_status, changed_at timestamptz NOT NULL, is_baseline boolean NOT NULL
);
CREATE TABLE IF NOT EXISTS dw.fact_attendance (
    registration_id uuid PRIMARY KEY REFERENCES dw.fact_registration,
    event_key bigint NOT NULL REFERENCES dw.dim_event,
    participant_key bigint NOT NULL REFERENCES dw.dim_participant,
    date_key date NOT NULL REFERENCES dw.dim_date, checked_in_at timestamptz NOT NULL
);
CREATE TABLE IF NOT EXISTS dw.fact_event_daily_snapshot (
    source_event_id uuid NOT NULL, date_key date NOT NULL REFERENCES dw.dim_date,
    event_key bigint NOT NULL REFERENCES dw.dim_event, capacity integer NOT NULL CHECK(capacity > 0),
    approved integer NOT NULL CHECK(approved >= 0), registrations integer NOT NULL,
    observed_at timestamptz NOT NULL, PRIMARY KEY(source_event_id,date_key)
);

CREATE OR REPLACE FUNCTION dw.load(payload jsonb, observed timestamptz) RETURNS void LANGUAGE plpgsql AS $$
BEGIN
    -- Temporary staging tables disappear at commit; no credentials or personal profiles enter the warehouse.
    CREATE TEMP TABLE s_events ON COMMIT DROP AS SELECT * FROM jsonb_to_recordset(payload->'events') AS x(
        id uuid,title text,category text,format text,location text,organizer_id uuid,venue_id uuid,event_at timestamptz,capacity integer,archived_at timestamptz);
    CREATE TEMP TABLE s_registrations ON COMMIT DROP AS SELECT * FROM jsonb_to_recordset(payload->'registrations') AS x(
        id uuid,user_id uuid,event_id uuid,status integer,created_at timestamptz,updated_at timestamptz);
    CREATE TEMP TABLE s_history ON COMMIT DROP AS SELECT * FROM jsonb_to_recordset(payload->'history') AS x(
        id bigint,registration_id uuid,previous_status integer,status integer,changed_at timestamptz,is_baseline boolean);
    CREATE TEMP TABLE s_attendance ON COMMIT DROP AS SELECT * FROM jsonb_to_recordset(payload->'attendance') AS x(
        registration_id uuid,checked_in_at timestamptz);
    IF EXISTS(SELECT 1 FROM s_registrations r LEFT JOIN s_events e ON e.id=r.event_id WHERE e.id IS NULL)
       OR EXISTS(SELECT 1 FROM s_registrations WHERE status NOT BETWEEN 0 AND 3)
       OR EXISTS(SELECT id FROM s_registrations GROUP BY id HAVING count(*)>1)
       OR EXISTS(SELECT id FROM s_events GROUP BY id HAVING count(*)>1)
       OR EXISTS(SELECT 1 FROM s_history h LEFT JOIN s_registrations r ON r.id=h.registration_id WHERE r.id IS NULL)
       OR EXISTS(SELECT 1 FROM s_attendance a LEFT JOIN s_registrations r ON r.id=a.registration_id WHERE r.id IS NULL)
    THEN RAISE EXCEPTION 'Invalid source keys or status'; END IF;

    INSERT INTO dw.dim_date
    SELECT d,extract(year FROM d)::int,extract(quarter FROM d)::int,extract(month FROM d)::int,extract(day FROM d)::int
    FROM (
        SELECT (observed AT TIME ZONE 'Europe/Kyiv')::date d
        UNION SELECT (created_at AT TIME ZONE 'Europe/Kyiv')::date FROM s_registrations
        UNION SELECT (event_at AT TIME ZONE 'Europe/Kyiv')::date FROM s_events
        UNION SELECT (changed_at AT TIME ZONE 'Europe/Kyiv')::date FROM s_history
        UNION SELECT (checked_in_at AT TIME ZONE 'Europe/Kyiv')::date FROM s_attendance
    ) dates ON CONFLICT DO NOTHING;
    INSERT INTO dw.dim_participant(source_id) SELECT DISTINCT user_id FROM s_registrations ON CONFLICT DO NOTHING;

    UPDATE dw.dim_event d SET valid_to=observed FROM s_events e
    WHERE d.source_id=e.id AND d.valid_to IS NULL AND
        ROW(d.title,d.category,d.format,d.location,d.organizer_id,d.venue_id,d.event_at,d.archived_at)
        IS DISTINCT FROM ROW(e.title,e.category,e.format,e.location,e.organizer_id,e.venue_id,e.event_at,e.archived_at);
    INSERT INTO dw.dim_event(source_id,title,category,format,location,organizer_id,venue_id,event_at,archived_at,valid_from)
    SELECT e.id,e.title,e.category,e.format,e.location,e.organizer_id,e.venue_id,e.event_at,e.archived_at,observed
    FROM s_events e WHERE NOT EXISTS(SELECT 1 FROM dw.dim_event d WHERE d.source_id=e.id AND d.valid_to IS NULL);

    INSERT INTO dw.fact_registration(registration_id,event_key,participant_key,status_key,date_key,created_at,updated_at)
    SELECT r.id,e.event_key,p.participant_key,r.status,(r.created_at AT TIME ZONE 'Europe/Kyiv')::date,r.created_at,r.updated_at
    FROM s_registrations r JOIN dw.dim_event e ON e.source_id=r.event_id AND e.valid_to IS NULL
    JOIN dw.dim_participant p ON p.source_id=r.user_id
    ON CONFLICT(registration_id) DO UPDATE SET status_key=excluded.status_key,updated_at=excluded.updated_at;

    INSERT INTO dw.fact_status_change
    SELECT h.id,h.registration_id,e.event_key,(h.changed_at AT TIME ZONE 'Europe/Kyiv')::date,h.previous_status,h.status,h.changed_at,h.is_baseline
    FROM s_history h JOIN s_registrations r ON r.id=h.registration_id
    JOIN dw.dim_event e ON e.source_id=r.event_id AND e.valid_to IS NULL ON CONFLICT DO NOTHING;
    INSERT INTO dw.fact_attendance
    SELECT a.registration_id,e.event_key,r.participant_key,(a.checked_in_at AT TIME ZONE 'Europe/Kyiv')::date,a.checked_in_at
    FROM s_attendance a JOIN dw.fact_registration r ON r.registration_id=a.registration_id
    JOIN s_registrations sr ON sr.id=a.registration_id
    JOIN dw.dim_event e ON e.source_id=sr.event_id AND e.valid_to IS NULL ON CONFLICT DO NOTHING;

    INSERT INTO dw.fact_event_daily_snapshot
    SELECT s.id,(observed AT TIME ZONE 'Europe/Kyiv')::date,e.event_key,s.capacity,
        count(r.id) FILTER(WHERE r.status=1)::int,count(r.id)::int,observed
    FROM s_events s JOIN dw.dim_event e ON e.source_id=s.id AND e.valid_to IS NULL
    LEFT JOIN s_registrations r ON r.event_id=s.id GROUP BY s.id,e.event_key,s.capacity
    ON CONFLICT(source_event_id,date_key) DO UPDATE SET event_key=excluded.event_key,capacity=excluded.capacity,
        approved=excluded.approved,registrations=excluded.registrations,observed_at=excluded.observed_at;
    INSERT INTO staging.batch(observed_at,event_count,registration_count)
    SELECT observed,(SELECT count(*) FROM s_events),(SELECT count(*) FROM s_registrations);
END $$;

CREATE OR REPLACE VIEW mart.event_metrics AS
WITH latest AS (
    SELECT DISTINCT ON(source_event_id) * FROM dw.fact_event_daily_snapshot ORDER BY source_event_id,date_key DESC
), attended AS (
    SELECT e.source_id,count(*)::int attendance FROM dw.fact_attendance a JOIN dw.dim_event e USING(event_key) GROUP BY e.source_id
), at_start AS (
    SELECT r.registration_id, e.source_id, e.event_at, h.status_key
    FROM dw.fact_registration r JOIN dw.dim_event original USING(event_key)
    JOIN dw.dim_event e ON e.source_id=original.source_id AND e.valid_to IS NULL
    LEFT JOIN LATERAL (
        SELECT status_key FROM dw.fact_status_change h WHERE h.registration_id=r.registration_id AND h.changed_at<=e.event_at
        ORDER BY changed_at DESC,source_id DESC LIMIT 1
    ) h ON true
    WHERE r.created_at<=e.event_at
), denominator AS (
    SELECT source_id,count(*) FILTER(WHERE status_key=1)::int approved_at_start,
        count(*) FILTER(WHERE status_key IS NULL)::int unknown_at_start FROM at_start GROUP BY source_id
)
SELECT e.source_id event_id,e.title,e.category,e.format,e.organizer_id,e.event_at,e.archived_at,
    s.registrations,s.approved,coalesce(a.attendance,0) attendance,s.capacity,
    round(100.0*s.approved/nullif(s.capacity,0),2) occupancy_percent,
    CASE WHEN e.event_at<=s.observed_at AND coalesce(d.unknown_at_start,0)=0
        THEN round(100.0*coalesce(a.attendance,0)/nullif(d.approved_at_start,0),2) END attendance_percent,
    s.observed_at
FROM latest s JOIN dw.dim_event e ON e.event_key=s.event_key
LEFT JOIN attended a ON a.source_id=e.source_id LEFT JOIN denominator d ON d.source_id=e.source_id;

CREATE OR REPLACE VIEW mart.registration_popularity AS
SELECT d.year,d.month,e.category,e.format,count(*) registrations
FROM dw.fact_registration r JOIN dw.dim_event e USING(event_key) JOIN dw.dim_date d USING(date_key)
GROUP BY d.year,d.month,e.category,e.format;
