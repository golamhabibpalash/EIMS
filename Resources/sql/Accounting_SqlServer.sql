-- ============================================================================
-- Accounts + Expenses (Finance > Accounts / Expenses) - SQL SERVER (schema; same content as the PostgreSQL script)
-- Creates AccountHeads, Vouchers, VoucherLines, AccountingSettings, ExpenseTypes, Expenses + indexes,
-- and seeds a starter chart of accounts and expense types into an EMPTY database only (a school's
-- own edits are never overwritten). Permissions ship in Accounting_Claims_SqlServer.sql.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Generated from the EF model
-- (ApplicationDbContext, "Accounting" block) - keep both provider scripts in step.
-- Auto-applied on boot by SchemaBootstrapper. UX_Vouchers_Source is a filtered index, so sessions
-- writing to Vouchers need QUOTED_IDENTIFIER ON (the app's connections have it; sqlcmd needs -I).
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[AccountHeads]', N'U') IS NULL
CREATE TABLE [AccountHeads] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(20) NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [AccountType] int NOT NULL,
    [IsCashOrBank] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [SystemKey] nvarchar(40) NULL,
    [Description] nvarchar(300) NULL,
    [OpeningBalance] decimal(18,2) NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_AccountHeads] PRIMARY KEY ([Id])
);

IF OBJECT_ID(N'[AccountingSettings]', N'U') IS NULL
CREATE TABLE [AccountingSettings] (
    [Id] int NOT NULL IDENTITY,
    [StartDate] datetime2 NULL,
    [FeeCashAccountId] int NULL,
    [FeeIncomeAccountId] int NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_AccountingSettings] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AccountingSettings_AccountHeads_FeeCashAccountId] FOREIGN KEY ([FeeCashAccountId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AccountingSettings_AccountHeads_FeeIncomeAccountId] FOREIGN KEY ([FeeIncomeAccountId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[Vouchers]', N'U') IS NULL
CREATE TABLE [Vouchers] (
    [Id] int NOT NULL IDENTITY,
    [VoucherNo] nvarchar(30) NOT NULL,
    [VoucherType] int NOT NULL,
    [VoucherDate] datetime2 NOT NULL,
    [Narration] nvarchar(500) NULL,
    [Reference] nvarchar(100) NULL,
    [Source] int NOT NULL,
    [SourceId] int NULL,
    [Amount] decimal(18,2) NOT NULL,
    [IsCancelled] bit NOT NULL,
    [CancelledBy] nvarchar(max) NULL,
    [CancelledAt] datetime2 NULL,
    [CancelReason] nvarchar(300) NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_Vouchers] PRIMARY KEY ([Id])
);

IF OBJECT_ID(N'[VoucherLines]', N'U') IS NULL
CREATE TABLE [VoucherLines] (
    [Id] int NOT NULL IDENTITY,
    [VoucherId] int NOT NULL,
    [AccountHeadId] int NOT NULL,
    [Debit] decimal(18,2) NOT NULL,
    [Credit] decimal(18,2) NOT NULL,
    [Note] nvarchar(300) NULL,
    CONSTRAINT [PK_VoucherLines] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_VoucherLines_AccountHeads_AccountHeadId] FOREIGN KEY ([AccountHeadId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_VoucherLines_Vouchers_VoucherId] FOREIGN KEY ([VoucherId]) REFERENCES [Vouchers] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[ExpenseTypes]', N'U') IS NULL
CREATE TABLE [ExpenseTypes] (
    [Id] int NOT NULL IDENTITY,
    [ExpenseTypeName] nvarchar(100) NOT NULL,
    [Description] nvarchar(300) NULL,
    [AccountHeadId] int NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_ExpenseTypes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ExpenseTypes_AccountHeads_AccountHeadId] FOREIGN KEY ([AccountHeadId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[Expenses]', N'U') IS NULL
CREATE TABLE [Expenses] (
    [Id] int NOT NULL IDENTITY,
    [ExpenseDate] datetime2 NOT NULL,
    [ExpenseTypeId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [PaidFromAccountId] int NOT NULL,
    [PaidTo] nvarchar(150) NULL,
    [Description] nvarchar(500) NULL,
    [ReferenceNo] nvarchar(100) NULL,
    [VoucherId] int NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_Expenses] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Expenses_AccountHeads_PaidFromAccountId] FOREIGN KEY ([PaidFromAccountId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Expenses_ExpenseTypes_ExpenseTypeId] FOREIGN KEY ([ExpenseTypeId]) REFERENCES [ExpenseTypes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Expenses_Vouchers_VoucherId] FOREIGN KEY ([VoucherId]) REFERENCES [Vouchers] ([Id]) ON DELETE NO ACTION
);

-- ---- Indexes --------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_AccountHeads_Code' AND [object_id] = OBJECT_ID(N'[AccountHeads]'))
    CREATE UNIQUE INDEX [UX_AccountHeads_Code] ON [AccountHeads] ([Code]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AccountingSettings_FeeCashAccountId' AND [object_id] = OBJECT_ID(N'[AccountingSettings]'))
    CREATE INDEX [IX_AccountingSettings_FeeCashAccountId] ON [AccountingSettings] ([FeeCashAccountId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AccountingSettings_FeeIncomeAccountId' AND [object_id] = OBJECT_ID(N'[AccountingSettings]'))
    CREATE INDEX [IX_AccountingSettings_FeeIncomeAccountId] ON [AccountingSettings] ([FeeIncomeAccountId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Vouchers_VoucherDate' AND [object_id] = OBJECT_ID(N'[Vouchers]'))
    CREATE INDEX [IX_Vouchers_VoucherDate] ON [Vouchers] ([VoucherDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_Vouchers_Source' AND [object_id] = OBJECT_ID(N'[Vouchers]'))
    CREATE UNIQUE INDEX [UX_Vouchers_Source] ON [Vouchers] ([Source], [SourceId]) WHERE [SourceId] IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_Vouchers_VoucherNo' AND [object_id] = OBJECT_ID(N'[Vouchers]'))
    CREATE UNIQUE INDEX [UX_Vouchers_VoucherNo] ON [Vouchers] ([VoucherNo]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VoucherLines_AccountHeadId' AND [object_id] = OBJECT_ID(N'[VoucherLines]'))
    CREATE INDEX [IX_VoucherLines_AccountHeadId] ON [VoucherLines] ([AccountHeadId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_VoucherLines_VoucherId' AND [object_id] = OBJECT_ID(N'[VoucherLines]'))
    CREATE INDEX [IX_VoucherLines_VoucherId] ON [VoucherLines] ([VoucherId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ExpenseTypes_AccountHeadId' AND [object_id] = OBJECT_ID(N'[ExpenseTypes]'))
    CREATE INDEX [IX_ExpenseTypes_AccountHeadId] ON [ExpenseTypes] ([AccountHeadId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_ExpenseTypes_Name' AND [object_id] = OBJECT_ID(N'[ExpenseTypes]'))
    CREATE UNIQUE INDEX [UX_ExpenseTypes_Name] ON [ExpenseTypes] ([ExpenseTypeName]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_ExpenseDate' AND [object_id] = OBJECT_ID(N'[Expenses]'))
    CREATE INDEX [IX_Expenses_ExpenseDate] ON [Expenses] ([ExpenseDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_ExpenseTypeId' AND [object_id] = OBJECT_ID(N'[Expenses]'))
    CREATE INDEX [IX_Expenses_ExpenseTypeId] ON [Expenses] ([ExpenseTypeId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_PaidFromAccountId' AND [object_id] = OBJECT_ID(N'[Expenses]'))
    CREATE INDEX [IX_Expenses_PaidFromAccountId] ON [Expenses] ([PaidFromAccountId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Expenses_VoucherId' AND [object_id] = OBJECT_ID(N'[Expenses]'))
    CREATE INDEX [IX_Expenses_VoucherId] ON [Expenses] ([VoucherId]);

-- ---- Starter chart of accounts (empty table only) --------------------------
-- AccountType: 1 Asset, 2 Liability, 3 Equity, 4 Income, 5 Expense.
IF NOT EXISTS (SELECT 1 FROM [AccountHeads])
    INSERT INTO [AccountHeads] ([Code], [Name], [AccountType], [IsCashOrBank], [IsActive], [SystemKey], [Description], [OpeningBalance], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    SELECT a.[Code], a.[Name], a.[Type], a.[Cash], 1, a.[SKey], NULL, 0, N'System', SYSUTCDATETIME(), N'System', SYSUTCDATETIME(), N''
    FROM (VALUES
        (N'1001', N'Cash in Hand', 1, 1, N'CASH'),
        (N'1002', N'Bank Account', 1, 1, N'BANK'),
        (N'1101', N'Advances & Deposits', 1, 0, NULL),
        (N'1201', N'Furniture & Equipment', 1, 0, NULL),
        (N'2001', N'Accounts Payable', 2, 0, NULL),
        (N'2002', N'Salary Payable', 2, 0, NULL),
        (N'3001', N'Capital Fund', 3, 0, N'CAPITAL'),
        (N'4001', N'Student Fees', 4, 0, N'FEE_INCOME'),
        (N'4002', N'Admission Fees', 4, 0, NULL),
        (N'4101', N'Donations & Grants', 4, 0, NULL),
        (N'4102', N'Other Income', 4, 0, NULL),
        (N'5001', N'Salaries & Allowances', 5, 0, NULL),
        (N'5002', N'Rent', 5, 0, NULL),
        (N'5003', N'Electricity & Utilities', 5, 0, NULL),
        (N'5004', N'Stationery & Printing', 5, 0, NULL),
        (N'5005', N'Repairs & Maintenance', 5, 0, NULL),
        (N'5006', N'Transport & Conveyance', 5, 0, NULL),
        (N'5007', N'Examination Expenses', 5, 0, NULL),
        (N'5008', N'Internet & Phone', 5, 0, NULL),
        (N'5009', N'Entertainment & Refreshments', 5, 0, NULL),
        (N'5099', N'Miscellaneous Expenses', 5, 0, NULL)) AS a([Code], [Name], [Type], [Cash], [SKey]);

-- One expense type per starter expense account (empty table only).
IF NOT EXISTS (SELECT 1 FROM [ExpenseTypes])
    INSERT INTO [ExpenseTypes] ([ExpenseTypeName], [Description], [AccountHeadId], [IsActive], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    SELECT h.[Name], NULL, h.[Id], 1, N'System', SYSUTCDATETIME(), N'System', SYSUTCDATETIME(), N''
    FROM [AccountHeads] h
    WHERE h.[AccountType] = 5 AND h.[CreatedBy] = N'System';

-- The single settings row. No start date: fee collections are not posted until a school sets one.
IF NOT EXISTS (SELECT 1 FROM [AccountingSettings])
    INSERT INTO [AccountingSettings] ([StartDate], [FeeCashAccountId], [FeeIncomeAccountId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (NULL,
            (SELECT TOP 1 [Id] FROM [AccountHeads] WHERE [SystemKey] = N'CASH'),
            (SELECT TOP 1 [Id] FROM [AccountHeads] WHERE [SystemKey] = N'FEE_INCOME'),
            N'System', SYSUTCDATETIME(), N'System', SYSUTCDATETIME(), N'');
