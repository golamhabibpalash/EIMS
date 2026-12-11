-- ============================================================================
-- Performance indexes - SQL SERVER
-- The attendance punch table (Tran_MachineRawPunch) had no index but its primary key, so every
-- "who punched today" check (dashboard, attendance screens, push/SMS notifier) scanned the whole
-- table, which grows every school day. Payment summaries by date scanned StudentPayment the same way.
--   IX_Tran_MachineRawPunch_PunchDatetime         - punches for a day / date range
--   IX_Tran_MachineRawPunch_CardNo_PunchDatetime  - one person's punches (profile, monthly report)
--   IX_StudentPayment_PaidDate                    - today's / this month's collection
-- IDEMPOTENT: safe to re-run; skips any index that already exists. Single batch, no GO.
-- Takes seconds on a school-sized database; no downtime needed. Same names as the EF model.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tran_MachineRawPunch_PunchDatetime' AND object_id = OBJECT_ID(N'[Tran_MachineRawPunch]'))
    CREATE INDEX [IX_Tran_MachineRawPunch_PunchDatetime] ON [Tran_MachineRawPunch] ([PunchDatetime]) INCLUDE ([CardNo]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tran_MachineRawPunch_CardNo_PunchDatetime' AND object_id = OBJECT_ID(N'[Tran_MachineRawPunch]'))
    CREATE INDEX [IX_Tran_MachineRawPunch_CardNo_PunchDatetime] ON [Tran_MachineRawPunch] ([CardNo], [PunchDatetime]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StudentPayment_PaidDate' AND object_id = OBJECT_ID(N'[StudentPayment]'))
    CREATE INDEX [IX_StudentPayment_PaidDate] ON [StudentPayment] ([PaidDate]);

SELECT OBJECT_NAME(object_id) AS [Table], name AS [Index]
FROM sys.indexes
WHERE name IN (N'IX_Tran_MachineRawPunch_PunchDatetime', N'IX_Tran_MachineRawPunch_CardNo_PunchDatetime', N'IX_StudentPayment_PaidDate');
