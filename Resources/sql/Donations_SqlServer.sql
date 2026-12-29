-- ============================================================================
-- Donations (Finance > Donations) - SQL SERVER (schema; same content as the PostgreSQL script)
-- Creates Donors, DonationFunds, Donations + indexes and, into an EMPTY DonationFunds table only,
-- a "General Donation" fund booked to the starter "Donations & Grants" income account (when the
-- school has it). Permissions ship in Donations_Claims_SqlServer.sql.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Run AFTER Accounting_SqlServer.sql.
-- Generated from the EF model (ApplicationDbContext, "Donations" block) - keep both provider scripts in step.
-- Auto-applied on boot by SchemaBootstrapper.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[Donors]', N'U') IS NULL
CREATE TABLE [Donors] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(20) NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [NameBangla] nvarchar(150) NULL,
    [DonorType] int NOT NULL,
    [ContactPerson] nvarchar(150) NULL,
    [Phone] nvarchar(20) NULL,
    [Email] nvarchar(150) NULL,
    [Address] nvarchar(300) NULL,
    [DonorSince] datetime2 NULL,
    [PriorDonations] decimal(18,2) NOT NULL,
    [Note] nvarchar(500) NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_Donors] PRIMARY KEY ([Id])
);

IF OBJECT_ID(N'[DonationFunds]', N'U') IS NULL
CREATE TABLE [DonationFunds] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(300) NULL,
    [AccountHeadId] int NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_DonationFunds] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DonationFunds_AccountHeads_AccountHeadId] FOREIGN KEY ([AccountHeadId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[Donations]', N'U') IS NULL
CREATE TABLE [Donations] (
    [Id] int NOT NULL IDENTITY,
    [ReceiptNo] nvarchar(30) NOT NULL,
    [DonationDate] datetime2 NOT NULL,
    [DonorId] int NOT NULL,
    [DonationFundId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Method] int NOT NULL,
    [ReceivedIntoAccountId] int NOT NULL,
    [ReferenceNo] nvarchar(100) NULL,
    [Note] nvarchar(500) NULL,
    [VoucherId] int NULL,
    [IsCancelled] bit NOT NULL,
    [CancelledBy] nvarchar(max) NULL,
    [CancelledAt] datetime2 NULL,
    [CancelReason] nvarchar(300) NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_Donations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Donations_AccountHeads_ReceivedIntoAccountId] FOREIGN KEY ([ReceivedIntoAccountId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Donations_DonationFunds_DonationFundId] FOREIGN KEY ([DonationFundId]) REFERENCES [DonationFunds] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Donations_Donors_DonorId] FOREIGN KEY ([DonorId]) REFERENCES [Donors] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Donations_Vouchers_VoucherId] FOREIGN KEY ([VoucherId]) REFERENCES [Vouchers] ([Id]) ON DELETE NO ACTION
);

-- ---- Indexes --------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_Donors_Code' AND [object_id] = OBJECT_ID(N'[Donors]'))
    CREATE UNIQUE INDEX [UX_Donors_Code] ON [Donors] ([Code]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donors_Name' AND [object_id] = OBJECT_ID(N'[Donors]'))
    CREATE INDEX [IX_Donors_Name] ON [Donors] ([Name]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_DonationFunds_Name' AND [object_id] = OBJECT_ID(N'[DonationFunds]'))
    CREATE UNIQUE INDEX [UX_DonationFunds_Name] ON [DonationFunds] ([Name]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_DonationFunds_AccountHeadId' AND [object_id] = OBJECT_ID(N'[DonationFunds]'))
    CREATE INDEX [IX_DonationFunds_AccountHeadId] ON [DonationFunds] ([AccountHeadId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_Donations_ReceiptNo' AND [object_id] = OBJECT_ID(N'[Donations]'))
    CREATE UNIQUE INDEX [UX_Donations_ReceiptNo] ON [Donations] ([ReceiptNo]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_DonationDate' AND [object_id] = OBJECT_ID(N'[Donations]'))
    CREATE INDEX [IX_Donations_DonationDate] ON [Donations] ([DonationDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_DonorId' AND [object_id] = OBJECT_ID(N'[Donations]'))
    CREATE INDEX [IX_Donations_DonorId] ON [Donations] ([DonorId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_DonationFundId' AND [object_id] = OBJECT_ID(N'[Donations]'))
    CREATE INDEX [IX_Donations_DonationFundId] ON [Donations] ([DonationFundId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_ReceivedIntoAccountId' AND [object_id] = OBJECT_ID(N'[Donations]'))
    CREATE INDEX [IX_Donations_ReceivedIntoAccountId] ON [Donations] ([ReceivedIntoAccountId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Donations_VoucherId' AND [object_id] = OBJECT_ID(N'[Donations]'))
    CREATE INDEX [IX_Donations_VoucherId] ON [Donations] ([VoucherId]);

-- ---- Starter fund (empty table only) ---------------------------------------
IF NOT EXISTS (SELECT 1 FROM [DonationFunds])
    INSERT INTO [DonationFunds] ([Name], [Description], [AccountHeadId], [IsActive], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    SELECT TOP 1 N'General Donation', NULL, h.[Id], 1, N'System', SYSUTCDATETIME(), N'System', SYSUTCDATETIME(), N''
    FROM [AccountHeads] h
    WHERE h.[AccountType] = 4 AND h.[Name] = N'Donations & Grants'
    ORDER BY h.[Id];
