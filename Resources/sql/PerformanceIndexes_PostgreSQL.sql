-- ============================================================================
-- Performance indexes - POSTGRESQL (same purpose as the SQL Server script)
-- The attendance punch table ("Tran_MachineRawPunch") had no index but its primary key, so every
-- "who punched today" check scanned the whole table. Payment summaries by date did the same.
--   IX_Tran_MachineRawPunch_PunchDatetime         - punches in a date range
--   IX_Tran_MachineRawPunch_PunchDay              - `PunchDatetime.Date == day` queries, which
--       Npgsql sends as date_trunc('day', ...); a plain column index can't serve those. Only
--       created when the column is "timestamp without time zone" (date_trunc on timestamptz
--       depends on the session time zone, so PostgreSQL refuses to index it).
--   IX_Tran_MachineRawPunch_CardNo_PunchDatetime  - one person's punches
--   IX_StudentPayment_PaidDate                    - today's / this month's collection
-- IDEMPOTENT: safe to re-run; works in DBeaver (no psql meta-commands). Run per school database,
-- e.g. psql -p 5433 -d sbd_<code> -f this.sql. No downtime needed on a school-sized database.
-- ============================================================================
CREATE INDEX IF NOT EXISTS "IX_Tran_MachineRawPunch_PunchDatetime" ON "Tran_MachineRawPunch" ("PunchDatetime");
CREATE INDEX IF NOT EXISTS "IX_Tran_MachineRawPunch_CardNo_PunchDatetime" ON "Tran_MachineRawPunch" ("CardNo", "PunchDatetime");
CREATE INDEX IF NOT EXISTS "IX_StudentPayment_PaidDate" ON "StudentPayment" ("PaidDate");

DO $$
BEGIN
    IF (SELECT data_type FROM information_schema.columns
        WHERE table_schema = current_schema() AND table_name = 'Tran_MachineRawPunch' AND column_name = 'PunchDatetime')
       = 'timestamp without time zone' THEN
        CREATE INDEX IF NOT EXISTS "IX_Tran_MachineRawPunch_PunchDay"
            ON "Tran_MachineRawPunch" (date_trunc('day', "PunchDatetime"));
    END IF;
END $$;

SELECT tablename, indexname FROM pg_indexes
WHERE indexname IN ('IX_Tran_MachineRawPunch_PunchDatetime', 'IX_Tran_MachineRawPunch_PunchDay',
                    'IX_Tran_MachineRawPunch_CardNo_PunchDatetime', 'IX_StudentPayment_PaidDate');
