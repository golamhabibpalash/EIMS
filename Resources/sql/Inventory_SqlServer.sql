-- ============================================================================
-- Inventory - SQL SERVER (schema; same content as the PostgreSQL script)
-- Creates the Inventory* tables + indexes, and seeds a starter setup (one Main Store, common units
-- and categories, settings) into EMPTY tables only (a school's own edits are never overwritten).
-- Permissions and the menu module ship in Inventory_Claims_SqlServer.sql.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Generated from the EF model
-- (ApplicationDbContext, "Inventory" block) - keep both provider scripts in step.
-- Needs Accounting_SqlServer.sql first (settings reference AccountHeads); both are auto-applied on
-- boot by SchemaBootstrapper, in that order.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[InventoryCategories]', N'U') IS NULL
CREATE TABLE [InventoryCategories] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(300) NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_InventoryCategories] PRIMARY KEY ([Id])
);

IF OBJECT_ID(N'[InventoryStores]', N'U') IS NULL
CREATE TABLE [InventoryStores] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Location] nvarchar(200) NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_InventoryStores] PRIMARY KEY ([Id])
);

IF OBJECT_ID(N'[InventorySuppliers]', N'U') IS NULL
CREATE TABLE [InventorySuppliers] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(150) NOT NULL,
    [ContactPerson] nvarchar(100) NULL,
    [Phone] nvarchar(30) NULL,
    [Email] nvarchar(100) NULL,
    [Address] nvarchar(300) NULL,
    [OpeningDue] decimal(18,2) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_InventorySuppliers] PRIMARY KEY ([Id])
);

IF OBJECT_ID(N'[InventoryUnits]', N'U') IS NULL
CREATE TABLE [InventoryUnits] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(30) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_InventoryUnits] PRIMARY KEY ([Id])
);

IF OBJECT_ID(N'[InventorySettings]', N'U') IS NULL
CREATE TABLE [InventorySettings] (
    [Id] int NOT NULL IDENTITY,
    [EnablePurchases] bit NOT NULL,
    [EnableIssues] bit NOT NULL,
    [EnableDamage] bit NOT NULL,
    [DamageRequiresApproval] bit NOT NULL,
    [PostToAccounts] bit NOT NULL,
    [PurchaseAccountId] int NULL,
    [DefaultPaidFromAccountId] int NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_InventorySettings] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_InventorySettings_AccountHeads_DefaultPaidFromAccountId] FOREIGN KEY ([DefaultPaidFromAccountId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventorySettings_AccountHeads_PurchaseAccountId] FOREIGN KEY ([PurchaseAccountId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[InventoryItems]', N'U') IS NULL
CREATE TABLE [InventoryItems] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(30) NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [CategoryId] int NOT NULL,
    [UnitId] int NOT NULL,
    [ReorderLevel] decimal(18,3) NOT NULL,
    [Description] nvarchar(300) NULL,
    [IsActive] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_InventoryItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_InventoryItems_InventoryCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [InventoryCategories] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryItems_InventoryUnits_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [InventoryUnits] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[InventoryDocuments]', N'U') IS NULL
CREATE TABLE [InventoryDocuments] (
    [Id] int NOT NULL IDENTITY,
    [DocType] int NOT NULL,
    [DocNo] nvarchar(30) NOT NULL,
    [DocDate] datetime2 NOT NULL,
    [Status] int NOT NULL,
    [StoreId] int NULL,
    [ToStoreId] int NULL,
    [SupplierId] int NULL,
    [EmployeeId] int NULL,
    [Reference] nvarchar(100) NULL,
    [Remarks] nvarchar(500) NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [PaidAmount] decimal(18,2) NOT NULL,
    [PaidFromAccountId] int NULL,
    [DecidedBy] nvarchar(max) NULL,
    [DecidedAt] datetime2 NULL,
    [DecisionNote] nvarchar(300) NULL,
    [CancelledBy] nvarchar(max) NULL,
    [CancelledAt] datetime2 NULL,
    [CancelReason] nvarchar(300) NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_InventoryDocuments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_InventoryDocuments_AccountHeads_PaidFromAccountId] FOREIGN KEY ([PaidFromAccountId]) REFERENCES [AccountHeads] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryDocuments_Employee_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employee] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryDocuments_InventoryStores_StoreId] FOREIGN KEY ([StoreId]) REFERENCES [InventoryStores] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryDocuments_InventoryStores_ToStoreId] FOREIGN KEY ([ToStoreId]) REFERENCES [InventoryStores] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryDocuments_InventorySuppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [InventorySuppliers] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[InventoryAttachments]', N'U') IS NULL
CREATE TABLE [InventoryAttachments] (
    [Id] int NOT NULL IDENTITY,
    [DocumentId] int NOT NULL,
    [StoredName] nvarchar(50) NOT NULL,
    [FileName] nvarchar(200) NOT NULL,
    [Size] bigint NOT NULL,
    [UploadedBy] nvarchar(max) NULL,
    [UploadedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_InventoryAttachments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_InventoryAttachments_InventoryDocuments_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [InventoryDocuments] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[InventoryDocumentHistories]', N'U') IS NULL
CREATE TABLE [InventoryDocumentHistories] (
    [Id] int NOT NULL IDENTITY,
    [DocumentId] int NOT NULL,
    [Action] nvarchar(40) NOT NULL,
    [Note] nvarchar(300) NULL,
    [By] nvarchar(max) NULL,
    [At] datetime2 NOT NULL,
    CONSTRAINT [PK_InventoryDocumentHistories] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_InventoryDocumentHistories_InventoryDocuments_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [InventoryDocuments] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[InventoryDocumentLines]', N'U') IS NULL
CREATE TABLE [InventoryDocumentLines] (
    [Id] int NOT NULL IDENTITY,
    [DocumentId] int NOT NULL,
    [ItemId] int NOT NULL,
    [Quantity] decimal(18,3) NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [DamageReason] int NULL,
    [Note] nvarchar(300) NULL,
    CONSTRAINT [PK_InventoryDocumentLines] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_InventoryDocumentLines_InventoryDocuments_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [InventoryDocuments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryDocumentLines_InventoryItems_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [InventoryItems] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[InventoryMovements]', N'U') IS NULL
CREATE TABLE [InventoryMovements] (
    [Id] int NOT NULL IDENTITY,
    [DocumentId] int NOT NULL,
    [ItemId] int NOT NULL,
    [StoreId] int NOT NULL,
    [MovementDate] datetime2 NOT NULL,
    [Quantity] decimal(18,3) NOT NULL,
    [Value] decimal(18,2) NOT NULL,
    [IsReversal] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_InventoryMovements] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_InventoryMovements_InventoryDocuments_DocumentId] FOREIGN KEY ([DocumentId]) REFERENCES [InventoryDocuments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryMovements_InventoryItems_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [InventoryItems] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InventoryMovements_InventoryStores_StoreId] FOREIGN KEY ([StoreId]) REFERENCES [InventoryStores] ([Id]) ON DELETE NO ACTION
);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryAttachments_DocumentId' AND [object_id] = OBJECT_ID(N'[InventoryAttachments]'))
    CREATE INDEX [IX_InventoryAttachments_DocumentId] ON [InventoryAttachments] ([DocumentId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_InventoryCategories_Name' AND [object_id] = OBJECT_ID(N'[InventoryCategories]'))
    CREATE UNIQUE INDEX [UX_InventoryCategories_Name] ON [InventoryCategories] ([Name]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocumentHistories_DocumentId' AND [object_id] = OBJECT_ID(N'[InventoryDocumentHistories]'))
    CREATE INDEX [IX_InventoryDocumentHistories_DocumentId] ON [InventoryDocumentHistories] ([DocumentId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocumentLines_DocumentId' AND [object_id] = OBJECT_ID(N'[InventoryDocumentLines]'))
    CREATE INDEX [IX_InventoryDocumentLines_DocumentId] ON [InventoryDocumentLines] ([DocumentId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocumentLines_ItemId' AND [object_id] = OBJECT_ID(N'[InventoryDocumentLines]'))
    CREATE INDEX [IX_InventoryDocumentLines_ItemId] ON [InventoryDocumentLines] ([ItemId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocuments_DocType_DocDate' AND [object_id] = OBJECT_ID(N'[InventoryDocuments]'))
    CREATE INDEX [IX_InventoryDocuments_DocType_DocDate] ON [InventoryDocuments] ([DocType], [DocDate]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocuments_EmployeeId' AND [object_id] = OBJECT_ID(N'[InventoryDocuments]'))
    CREATE INDEX [IX_InventoryDocuments_EmployeeId] ON [InventoryDocuments] ([EmployeeId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocuments_PaidFromAccountId' AND [object_id] = OBJECT_ID(N'[InventoryDocuments]'))
    CREATE INDEX [IX_InventoryDocuments_PaidFromAccountId] ON [InventoryDocuments] ([PaidFromAccountId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocuments_StoreId' AND [object_id] = OBJECT_ID(N'[InventoryDocuments]'))
    CREATE INDEX [IX_InventoryDocuments_StoreId] ON [InventoryDocuments] ([StoreId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocuments_SupplierId' AND [object_id] = OBJECT_ID(N'[InventoryDocuments]'))
    CREATE INDEX [IX_InventoryDocuments_SupplierId] ON [InventoryDocuments] ([SupplierId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryDocuments_ToStoreId' AND [object_id] = OBJECT_ID(N'[InventoryDocuments]'))
    CREATE INDEX [IX_InventoryDocuments_ToStoreId] ON [InventoryDocuments] ([ToStoreId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_InventoryDocuments_DocNo' AND [object_id] = OBJECT_ID(N'[InventoryDocuments]'))
    CREATE UNIQUE INDEX [UX_InventoryDocuments_DocNo] ON [InventoryDocuments] ([DocNo]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryItems_CategoryId' AND [object_id] = OBJECT_ID(N'[InventoryItems]'))
    CREATE INDEX [IX_InventoryItems_CategoryId] ON [InventoryItems] ([CategoryId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryItems_UnitId' AND [object_id] = OBJECT_ID(N'[InventoryItems]'))
    CREATE INDEX [IX_InventoryItems_UnitId] ON [InventoryItems] ([UnitId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_InventoryItems_Code' AND [object_id] = OBJECT_ID(N'[InventoryItems]'))
    CREATE UNIQUE INDEX [UX_InventoryItems_Code] ON [InventoryItems] ([Code]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryMovements_DocumentId' AND [object_id] = OBJECT_ID(N'[InventoryMovements]'))
    CREATE INDEX [IX_InventoryMovements_DocumentId] ON [InventoryMovements] ([DocumentId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryMovements_ItemId_StoreId' AND [object_id] = OBJECT_ID(N'[InventoryMovements]'))
    CREATE INDEX [IX_InventoryMovements_ItemId_StoreId] ON [InventoryMovements] ([ItemId], [StoreId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryMovements_MovementDate' AND [object_id] = OBJECT_ID(N'[InventoryMovements]'))
    CREATE INDEX [IX_InventoryMovements_MovementDate] ON [InventoryMovements] ([MovementDate]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventoryMovements_StoreId' AND [object_id] = OBJECT_ID(N'[InventoryMovements]'))
    CREATE INDEX [IX_InventoryMovements_StoreId] ON [InventoryMovements] ([StoreId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventorySettings_DefaultPaidFromAccountId' AND [object_id] = OBJECT_ID(N'[InventorySettings]'))
    CREATE INDEX [IX_InventorySettings_DefaultPaidFromAccountId] ON [InventorySettings] ([DefaultPaidFromAccountId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_InventorySettings_PurchaseAccountId' AND [object_id] = OBJECT_ID(N'[InventorySettings]'))
    CREATE INDEX [IX_InventorySettings_PurchaseAccountId] ON [InventorySettings] ([PurchaseAccountId]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_InventoryStores_Name' AND [object_id] = OBJECT_ID(N'[InventoryStores]'))
    CREATE UNIQUE INDEX [UX_InventoryStores_Name] ON [InventoryStores] ([Name]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_InventorySuppliers_Name' AND [object_id] = OBJECT_ID(N'[InventorySuppliers]'))
    CREATE UNIQUE INDEX [UX_InventorySuppliers_Name] ON [InventorySuppliers] ([Name]);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_InventoryUnits_Name' AND [object_id] = OBJECT_ID(N'[InventoryUnits]'))
    CREATE UNIQUE INDEX [UX_InventoryUnits_Name] ON [InventoryUnits] ([Name]);

-- ---- Starter setup (empty tables only) -------------------------------------
IF NOT EXISTS (SELECT 1 FROM [InventoryStores])
    INSERT INTO [InventoryStores] ([Name], [Location], [IsActive], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (N'Main Store', NULL, 1, N'Seed', SYSUTCDATETIME(), N'Seed', SYSUTCDATETIME(), N'');

IF NOT EXISTS (SELECT 1 FROM [InventoryUnits])
    INSERT INTO [InventoryUnits] ([Name], [IsActive], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    SELECT u.name, 1, N'Seed', SYSUTCDATETIME(), N'Seed', SYSUTCDATETIME(), N''
    FROM (VALUES (N'pcs'), (N'box'), (N'packet'), (N'ream'), (N'dozen'), (N'set'), (N'kg'), (N'litre')) AS u(name);

IF NOT EXISTS (SELECT 1 FROM [InventoryCategories])
    INSERT INTO [InventoryCategories] ([Name], [Description], [IsActive], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    SELECT c.name, NULL, 1, N'Seed', SYSUTCDATETIME(), N'Seed', SYSUTCDATETIME(), N''
    FROM (VALUES (N'Stationery'), (N'Printing & Exam'), (N'Cleaning'), (N'Laboratory'), (N'Sports'), (N'Electrical'), (N'Office Supplies')) AS c(name);

IF NOT EXISTS (SELECT 1 FROM [InventorySettings])
    INSERT INTO [InventorySettings] ([EnablePurchases], [EnableIssues], [EnableDamage], [DamageRequiresApproval], [PostToAccounts],
        [PurchaseAccountId], [DefaultPaidFromAccountId], [CreatedBy], [CreatedAt], [EditedBy], [EditedAt], [MACAddress])
    VALUES (1, 1, 1, 1, 1,
        (SELECT TOP 1 [Id] FROM [AccountHeads] WHERE [Code] = N'5004' AND [AccountType] = 5),
        (SELECT TOP 1 [Id] FROM [AccountHeads] WHERE [SystemKey] = N'CASH'),
        N'Seed', SYSUTCDATETIME(), N'Seed', SYSUTCDATETIME(), N'');
