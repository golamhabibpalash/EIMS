-- ============================================================================
-- Teacher / Employee Evaluation module - SQL SERVER (schema)
-- Creates the 19 Evaluation* tables + indexes. Permissions ship separately in
-- Evaluation_Claims_SqlServer.sql (run that after this one).
--
-- Anonymity note: EvaluationBallotLedger knows the voter and enforces one-vote via
-- UX_EvaluationBallotLedger_OneVote; EvaluationBallots/Scores hold NO voter reference and are
-- never joined to the ledger. Do not add any column that links them.
--
-- IDEMPOTENT: safe to re-run. Single batch, no GO. Generated from the EF model
-- (ApplicationDbContext.ConfigureEvaluation) - keep both provider scripts in step.
-- Run on each instance BEFORE deploying the release that introduces the module.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF OBJECT_ID(N'[EvaluationTemplates]', N'U') IS NULL
CREATE TABLE [EvaluationTemplates] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(500) NULL,
    [TargetType] int NULL,
    [Status] bit NOT NULL,
    [DisplayOrder] int NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationTemplates] PRIMARY KEY ([Id])
);

IF OBJECT_ID(N'[EvaluationTemplateVersions]', N'U') IS NULL
CREATE TABLE [EvaluationTemplateVersions] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationTemplateId] int NOT NULL,
    [VersionNumber] int NOT NULL,
    [IsCurrent] bit NOT NULL,
    [WeightedScoringEnabled] bit NOT NULL,
    [EffectiveFrom] datetime2 NOT NULL,
    [EffectiveTo] datetime2 NULL,
    [Notes] nvarchar(500) NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationTemplateVersions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationTemplateVersions_EvaluationTemplates_EvaluationTemplateId] FOREIGN KEY ([EvaluationTemplateId]) REFERENCES [EvaluationTemplates] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationCriteria]', N'U') IS NULL
CREATE TABLE [EvaluationCriteria] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationTemplateVersionId] int NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Description] nvarchar(500) NULL,
    [MinScore] int NOT NULL,
    [MaxScore] int NOT NULL,
    [WeightPercent] decimal(5,2) NOT NULL,
    [AppliesToTeachers] bit NOT NULL,
    [AppliesToEmployees] bit NOT NULL,
    [AppliesToStudentVoters] bit NOT NULL,
    [AppliesToTeacherVoters] bit NOT NULL,
    [AppliesToEmployeeVoters] bit NOT NULL,
    [IsRequired] bit NOT NULL,
    [Status] bit NOT NULL,
    [DisplayOrder] int NOT NULL,
    [EffectiveFrom] datetime2 NULL,
    [EffectiveTo] datetime2 NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationCriteria] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationCriteria_EvaluationTemplateVersions_EvaluationTemplateVersionId] FOREIGN KEY ([EvaluationTemplateVersionId]) REFERENCES [EvaluationTemplateVersions] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationPeriods]', N'U') IS NULL
CREATE TABLE [EvaluationPeriods] (
    [Id] int NOT NULL IDENTITY,
    [AcademicSessionId] int NOT NULL,
    [Year] int NOT NULL,
    [Month] int NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [StartDate] datetime2 NOT NULL,
    [EndDate] datetime2 NOT NULL,
    [VotingOpensAt] datetime2 NOT NULL,
    [VotingClosesAt] datetime2 NOT NULL,
    [EvaluationTemplateId] int NOT NULL,
    [EvaluationTemplateVersionId] int NOT NULL,
    [ScoringPolicy] int NOT NULL,
    [WeightedScoringEnabled] bit NOT NULL,
    [MinParticipationThreshold] int NOT NULL,
    [EligibleStudentVoters] bit NOT NULL,
    [EligibleTeacherVoters] bit NOT NULL,
    [EligibleEmployeeVoters] bit NOT NULL,
    [IncludeTeacherTargets] bit NOT NULL,
    [IncludeEmployeeTargets] bit NOT NULL,
    [AttendanceIntegrationEnabled] bit NOT NULL,
    [CombinedScoringEnabled] bit NOT NULL,
    [VotingWeightPercent] decimal(5,2) NOT NULL,
    [AttendanceWeightPercent] decimal(5,2) NOT NULL,
    [ManagementWeightPercent] decimal(5,2) NOT NULL,
    [YearlyAggregationPolicy] int NOT NULL,
    [TieBreakPolicy] int NOT NULL,
    [Status] int NOT NULL,
    [CalculatedAt] datetime2 NULL,
    [ApprovedAt] datetime2 NULL,
    [ApprovedBy] nvarchar(450) NULL,
    [NeedsRecalc] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationPeriods] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationPeriods_AcademicSession_AcademicSessionId] FOREIGN KEY ([AcademicSessionId]) REFERENCES [AcademicSession] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationPeriods_EvaluationTemplateVersions_EvaluationTemplateVersionId] FOREIGN KEY ([EvaluationTemplateVersionId]) REFERENCES [EvaluationTemplateVersions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationPeriods_EvaluationTemplates_EvaluationTemplateId] FOREIGN KEY ([EvaluationTemplateId]) REFERENCES [EvaluationTemplates] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationPeriodCriteria]', N'U') IS NULL
CREATE TABLE [EvaluationPeriodCriteria] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [SourceCriterionId] int NULL,
    [Name] nvarchar(150) NOT NULL,
    [Description] nvarchar(500) NULL,
    [MinScore] int NOT NULL,
    [MaxScore] int NOT NULL,
    [WeightPercent] decimal(5,2) NOT NULL,
    [AppliesToTeachers] bit NOT NULL,
    [AppliesToEmployees] bit NOT NULL,
    [AppliesToStudentVoters] bit NOT NULL,
    [AppliesToTeacherVoters] bit NOT NULL,
    [AppliesToEmployeeVoters] bit NOT NULL,
    [IsRequired] bit NOT NULL,
    [DisplayOrder] int NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationPeriodCriteria] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationPeriodCriteria_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationGroupWeights]', N'U') IS NULL
CREATE TABLE [EvaluationGroupWeights] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [VoterType] int NOT NULL,
    [WeightPercent] decimal(5,2) NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationGroupWeights] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationGroupWeights_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationEligibleVoters]', N'U') IS NULL
CREATE TABLE [EvaluationEligibleVoters] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [VoterType] int NOT NULL,
    [VoterReferenceId] int NOT NULL,
    [DisplayName] nvarchar(max) NULL,
    [IsEligible] bit NOT NULL,
    [SnapshotAt] datetime2 NOT NULL,
    CONSTRAINT [PK_EvaluationEligibleVoters] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationEligibleVoters_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationTargets]', N'U') IS NULL
CREATE TABLE [EvaluationTargets] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [EmployeeId] int NOT NULL,
    [TargetType] int NOT NULL,
    [EmployeeNameSnapshot] nvarchar(max) NULL,
    [EmployeeNameBanglaSnapshot] nvarchar(max) NULL,
    [DesignationSnapshot] nvarchar(max) NULL,
    [EmployeeTypeSnapshot] nvarchar(max) NULL,
    [PhotoSnapshot] nvarchar(max) NULL,
    [IsActiveSnapshot] bit NOT NULL,
    [SnapshotAt] datetime2 NOT NULL,
    CONSTRAINT [PK_EvaluationTargets] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationTargets_Employee_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employee] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationTargets_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationBallotLedger]', N'U') IS NULL
CREATE TABLE [EvaluationBallotLedger] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [EvaluationTargetId] int NOT NULL,
    [VoterType] int NOT NULL,
    [VoterReferenceId] int NOT NULL,
    [SubmittedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_EvaluationBallotLedger] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationBallotLedger_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationBallotLedger_EvaluationTargets_EvaluationTargetId] FOREIGN KEY ([EvaluationTargetId]) REFERENCES [EvaluationTargets] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationBallots]', N'U') IS NULL
CREATE TABLE [EvaluationBallots] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [EvaluationTargetId] int NOT NULL,
    [VoterGroup] int NOT NULL,
    [SubmittedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_EvaluationBallots] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationBallots_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationBallots_EvaluationTargets_EvaluationTargetId] FOREIGN KEY ([EvaluationTargetId]) REFERENCES [EvaluationTargets] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationBallotScores]', N'U') IS NULL
CREATE TABLE [EvaluationBallotScores] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationBallotId] int NOT NULL,
    [EvaluationPeriodCriterionId] int NOT NULL,
    [Score] int NOT NULL,
    CONSTRAINT [PK_EvaluationBallotScores] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationBallotScores_EvaluationBallots_EvaluationBallotId] FOREIGN KEY ([EvaluationBallotId]) REFERENCES [EvaluationBallots] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationBallotScores_EvaluationPeriodCriteria_EvaluationPeriodCriterionId] FOREIGN KEY ([EvaluationPeriodCriterionId]) REFERENCES [EvaluationPeriodCriteria] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationAttendanceSnapshots]', N'U') IS NULL
CREATE TABLE [EvaluationAttendanceSnapshots] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [EvaluationTargetId] int NOT NULL,
    [EmployeeId] int NOT NULL,
    [WorkingDays] int NOT NULL,
    [PresentDays] int NOT NULL,
    [AbsentDays] int NOT NULL,
    [AttendancePercent] decimal(5,2) NOT NULL,
    [AttendanceScore] decimal(9,4) NOT NULL,
    [SourceFrom] datetime2 NOT NULL,
    [SourceTo] datetime2 NOT NULL,
    [GeneratedAt] datetime2 NOT NULL,
    [NeedsRecalc] bit NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationAttendanceSnapshots] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationAttendanceSnapshots_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationAttendanceSnapshots_EvaluationTargets_EvaluationTargetId] FOREIGN KEY ([EvaluationTargetId]) REFERENCES [EvaluationTargets] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationAuthorityAssessments]', N'U') IS NULL
CREATE TABLE [EvaluationAuthorityAssessments] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [EvaluationTargetId] int NOT NULL,
    [Score] decimal(9,4) NOT NULL,
    [MaxScore] decimal(9,4) NOT NULL,
    [Note] nvarchar(1000) NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationAuthorityAssessments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationAuthorityAssessments_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationAuthorityAssessments_EvaluationTargets_EvaluationTargetId] FOREIGN KEY ([EvaluationTargetId]) REFERENCES [EvaluationTargets] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationMonthlyResults]', N'U') IS NULL
CREATE TABLE [EvaluationMonthlyResults] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NOT NULL,
    [EvaluationTargetId] int NOT NULL,
    [VotingScore] decimal(9,4) NOT NULL,
    [AttendanceScore] decimal(9,4) NULL,
    [ManagementScore] decimal(9,4) NULL,
    [CombinedScore] decimal(9,4) NULL,
    [ValidBallotCount] int NOT NULL,
    [StudentBallotCount] int NOT NULL,
    [TeacherBallotCount] int NOT NULL,
    [EmployeeBallotCount] int NOT NULL,
    [MeetsParticipationThreshold] bit NOT NULL,
    [Rank] int NULL,
    [CalculatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_EvaluationMonthlyResults] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationMonthlyResults_EvaluationPeriods_EvaluationPeriodId] FOREIGN KEY ([EvaluationPeriodId]) REFERENCES [EvaluationPeriods] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationMonthlyResults_EvaluationTargets_EvaluationTargetId] FOREIGN KEY ([EvaluationTargetId]) REFERENCES [EvaluationTargets] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationMonthlyCriterionScores]', N'U') IS NULL
CREATE TABLE [EvaluationMonthlyCriterionScores] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationMonthlyResultId] int NOT NULL,
    [EvaluationPeriodCriterionId] int NOT NULL,
    [AverageScore] decimal(9,4) NOT NULL,
    [WeightPercent] decimal(5,2) NOT NULL,
    [BallotCount] int NOT NULL,
    CONSTRAINT [PK_EvaluationMonthlyCriterionScores] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationMonthlyCriterionScores_EvaluationMonthlyResults_EvaluationMonthlyResultId] FOREIGN KEY ([EvaluationMonthlyResultId]) REFERENCES [EvaluationMonthlyResults] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationMonthlyCriterionScores_EvaluationPeriodCriteria_EvaluationPeriodCriterionId] FOREIGN KEY ([EvaluationPeriodCriterionId]) REFERENCES [EvaluationPeriodCriteria] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationYearlyResults]', N'U') IS NULL
CREATE TABLE [EvaluationYearlyResults] (
    [Id] int NOT NULL IDENTITY,
    [AcademicSessionId] int NOT NULL,
    [Year] int NOT NULL,
    [EmployeeId] int NOT NULL,
    [TargetType] int NOT NULL,
    [EmployeeNameSnapshot] nvarchar(max) NULL,
    [DesignationSnapshot] nvarchar(max) NULL,
    [AggregationPolicy] int NOT NULL,
    [ScoreType] int NOT NULL,
    [FinalScore] decimal(9,4) NOT NULL,
    [MonthsIncluded] int NOT NULL,
    [MonthsExcluded] int NOT NULL,
    [Rank] int NULL,
    [CalculatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_EvaluationYearlyResults] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationYearlyResults_AcademicSession_AcademicSessionId] FOREIGN KEY ([AcademicSessionId]) REFERENCES [AcademicSession] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EvaluationYearlyResults_Employee_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employee] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationPublications]', N'U') IS NULL
CREATE TABLE [EvaluationPublications] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [AcademicSessionId] int NOT NULL,
    [Year] int NOT NULL,
    [Month] int NULL,
    [EvaluationPeriodId] int NULL,
    [TargetType] int NULL,
    [ScoreType] int NOT NULL,
    [Audience] int NOT NULL,
    [ShowScores] bit NOT NULL,
    [TopN] int NULL,
    [IsPublished] bit NOT NULL,
    [PublishAt] datetime2 NULL,
    [PublishedAt] datetime2 NULL,
    [PublishedBy] nvarchar(450) NULL,
    [UnpublishedAt] datetime2 NULL,
    [Version] int NOT NULL,
    [SupersedesPublicationId] int NULL,
    [SnapshotAt] datetime2 NOT NULL,
    [CreatedBy] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [EditedBy] nvarchar(max) NULL,
    [EditedAt] datetime2 NOT NULL,
    [MACAddress] nvarchar(max) NULL,
    CONSTRAINT [PK_EvaluationPublications] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationPublications_AcademicSession_AcademicSessionId] FOREIGN KEY ([AcademicSessionId]) REFERENCES [AcademicSession] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationPublicationItems]', N'U') IS NULL
CREATE TABLE [EvaluationPublicationItems] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPublicationId] int NOT NULL,
    [Rank] int NOT NULL,
    [TargetType] int NOT NULL,
    [EmployeeId] int NOT NULL,
    [DisplayName] nvarchar(max) NULL,
    [DesignationSnapshot] nvarchar(max) NULL,
    [PhotoSnapshot] nvarchar(max) NULL,
    [Score] decimal(9,4) NULL,
    [ValidBallotCount] int NULL,
    CONSTRAINT [PK_EvaluationPublicationItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluationPublicationItems_EvaluationPublications_EvaluationPublicationId] FOREIGN KEY ([EvaluationPublicationId]) REFERENCES [EvaluationPublications] ([Id]) ON DELETE NO ACTION
);

IF OBJECT_ID(N'[EvaluationAuditLogs]', N'U') IS NULL
CREATE TABLE [EvaluationAuditLogs] (
    [Id] int NOT NULL IDENTITY,
    [EvaluationPeriodId] int NULL,
    [Action] nvarchar(80) NOT NULL,
    [EntityType] nvarchar(80) NULL,
    [EntityId] int NULL,
    [PerformedBy] nvarchar(450) NULL,
    [PerformedAt] datetime2 NOT NULL,
    [Details] nvarchar(2000) NULL,
    CONSTRAINT [PK_EvaluationAuditLogs] PRIMARY KEY ([Id])
);

-- ---- Indexes --------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalTemplateVersions_Template_IsCurrent' AND [object_id] = OBJECT_ID(N'[EvaluationTemplateVersions]'))
    CREATE INDEX [IX_EvalTemplateVersions_Template_IsCurrent] ON [EvaluationTemplateVersions] ([EvaluationTemplateId], [IsCurrent]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalTemplateVersions_Template_Version' AND [object_id] = OBJECT_ID(N'[EvaluationTemplateVersions]'))
    CREATE UNIQUE INDEX [UX_EvalTemplateVersions_Template_Version] ON [EvaluationTemplateVersions] ([EvaluationTemplateId], [VersionNumber]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalCriteria_Version_Order' AND [object_id] = OBJECT_ID(N'[EvaluationCriteria]'))
    CREATE INDEX [IX_EvalCriteria_Version_Order] ON [EvaluationCriteria] ([EvaluationTemplateVersionId], [DisplayOrder]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalPeriods_Session_Year_Month' AND [object_id] = OBJECT_ID(N'[EvaluationPeriods]'))
    CREATE INDEX [IX_EvalPeriods_Session_Year_Month] ON [EvaluationPeriods] ([AcademicSessionId], [Year], [Month]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalPeriods_Status' AND [object_id] = OBJECT_ID(N'[EvaluationPeriods]'))
    CREATE INDEX [IX_EvalPeriods_Status] ON [EvaluationPeriods] ([Status]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvaluationPeriods_SessionYearMonth_Active' AND [object_id] = OBJECT_ID(N'[EvaluationPeriods]'))
    CREATE UNIQUE INDEX [UX_EvaluationPeriods_SessionYearMonth_Active] ON [EvaluationPeriods] ([AcademicSessionId], [Year], [Month]) WHERE [Status] <> 9;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalPeriodCriteria_Period_Order' AND [object_id] = OBJECT_ID(N'[EvaluationPeriodCriteria]'))
    CREATE INDEX [IX_EvalPeriodCriteria_Period_Order] ON [EvaluationPeriodCriteria] ([EvaluationPeriodId], [DisplayOrder]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalGroupWeights_Period_VoterType' AND [object_id] = OBJECT_ID(N'[EvaluationGroupWeights]'))
    CREATE UNIQUE INDEX [UX_EvalGroupWeights_Period_VoterType] ON [EvaluationGroupWeights] ([EvaluationPeriodId], [VoterType]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalEligibleVoters_Period_Voter' AND [object_id] = OBJECT_ID(N'[EvaluationEligibleVoters]'))
    CREATE UNIQUE INDEX [UX_EvalEligibleVoters_Period_Voter] ON [EvaluationEligibleVoters] ([EvaluationPeriodId], [VoterType], [VoterReferenceId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalTargets_Period_Employee' AND [object_id] = OBJECT_ID(N'[EvaluationTargets]'))
    CREATE UNIQUE INDEX [UX_EvalTargets_Period_Employee] ON [EvaluationTargets] ([EvaluationPeriodId], [EmployeeId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalTargets_Period_Type' AND [object_id] = OBJECT_ID(N'[EvaluationTargets]'))
    CREATE INDEX [IX_EvalTargets_Period_Type] ON [EvaluationTargets] ([EvaluationPeriodId], [TargetType]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvaluationBallotLedger_OneVote' AND [object_id] = OBJECT_ID(N'[EvaluationBallotLedger]'))
    CREATE UNIQUE INDEX [UX_EvaluationBallotLedger_OneVote] ON [EvaluationBallotLedger] ([EvaluationPeriodId], [EvaluationTargetId], [VoterType], [VoterReferenceId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalBallotLedger_Period_Voter' AND [object_id] = OBJECT_ID(N'[EvaluationBallotLedger]'))
    CREATE INDEX [IX_EvalBallotLedger_Period_Voter] ON [EvaluationBallotLedger] ([EvaluationPeriodId], [VoterType], [VoterReferenceId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalBallots_Period_Target' AND [object_id] = OBJECT_ID(N'[EvaluationBallots]'))
    CREATE INDEX [IX_EvalBallots_Period_Target] ON [EvaluationBallots] ([EvaluationPeriodId], [EvaluationTargetId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalBallotScores_Ballot_Criterion' AND [object_id] = OBJECT_ID(N'[EvaluationBallotScores]'))
    CREATE UNIQUE INDEX [UX_EvalBallotScores_Ballot_Criterion] ON [EvaluationBallotScores] ([EvaluationBallotId], [EvaluationPeriodCriterionId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalBallotScores_Criterion' AND [object_id] = OBJECT_ID(N'[EvaluationBallotScores]'))
    CREATE INDEX [IX_EvalBallotScores_Criterion] ON [EvaluationBallotScores] ([EvaluationPeriodCriterionId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalAttendanceSnap_Period_Target' AND [object_id] = OBJECT_ID(N'[EvaluationAttendanceSnapshots]'))
    CREATE UNIQUE INDEX [UX_EvalAttendanceSnap_Period_Target] ON [EvaluationAttendanceSnapshots] ([EvaluationPeriodId], [EvaluationTargetId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalAuthorityAssess_Period_Target' AND [object_id] = OBJECT_ID(N'[EvaluationAuthorityAssessments]'))
    CREATE UNIQUE INDEX [UX_EvalAuthorityAssess_Period_Target] ON [EvaluationAuthorityAssessments] ([EvaluationPeriodId], [EvaluationTargetId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalMonthlyResults_Period_Target' AND [object_id] = OBJECT_ID(N'[EvaluationMonthlyResults]'))
    CREATE UNIQUE INDEX [UX_EvalMonthlyResults_Period_Target] ON [EvaluationMonthlyResults] ([EvaluationPeriodId], [EvaluationTargetId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalMonthlyCritScores_Result_Criterion' AND [object_id] = OBJECT_ID(N'[EvaluationMonthlyCriterionScores]'))
    CREATE UNIQUE INDEX [UX_EvalMonthlyCritScores_Result_Criterion] ON [EvaluationMonthlyCriterionScores] ([EvaluationMonthlyResultId], [EvaluationPeriodCriterionId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'UX_EvalYearlyResults_Session_Year_Emp_ScoreType' AND [object_id] = OBJECT_ID(N'[EvaluationYearlyResults]'))
    CREATE UNIQUE INDEX [UX_EvalYearlyResults_Session_Year_Emp_ScoreType] ON [EvaluationYearlyResults] ([AcademicSessionId], [Year], [EmployeeId], [ScoreType]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalPublications_Published_Audience' AND [object_id] = OBJECT_ID(N'[EvaluationPublications]'))
    CREATE INDEX [IX_EvalPublications_Published_Audience] ON [EvaluationPublications] ([IsPublished], [Audience]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalPublicationItems_Publication_Rank' AND [object_id] = OBJECT_ID(N'[EvaluationPublicationItems]'))
    CREATE INDEX [IX_EvalPublicationItems_Publication_Rank] ON [EvaluationPublicationItems] ([EvaluationPublicationId], [Rank]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_EvalAuditLogs_Period_PerformedAt' AND [object_id] = OBJECT_ID(N'[EvaluationAuditLogs]'))
    CREATE INDEX [IX_EvalAuditLogs_Period_PerformedAt] ON [EvaluationAuditLogs] ([EvaluationPeriodId], [PerformedAt]);
