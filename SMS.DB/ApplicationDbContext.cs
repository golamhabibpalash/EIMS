
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using SMS.Entities.AdditionalModels.Finance;
using SMS.Entities.RptModels;
using SMS.Entities.RptModels.AttendanceVM;
using SMS.Entities.RptModels.Results;
using SMS.Entities.RptModels.StudentPayment;
using System.ComponentModel.DataAnnotations.Schema;

namespace SMS.DB
{
    public class ApplicationDbContext : IdentityDbContext
    {

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        #region A
        public DbSet<AcademicClass> AcademicClass { get; set; }
        public DbSet<AcademicSection> AcademicSection { get; set; }
        public DbSet<AcademicSession> AcademicSession { get; set; }
        public DbSet<AcademicSubject> AcademicSubject { get; set; }
        public DbSet<AcademicClassSubject> AcademicClassSubjects { get; set; }
        public DbSet<AcademicSubjectType> AcademicSubjectType { get; set; }
        public DbSet<AcademicExamType> AcademicExamTypes { get; set; }
        public DbSet<AcademicExam> AcademicExams { get; set; }
        public DbSet<AcademicExamGroup> AcademicExamGroups { get; set; }
        public DbSet<AcademicExamDetail> AcademicExamDetails { get; set; }
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<ApplicationSettings> ApplicationSettings { get; set; }
        public DbSet<AppliedStudent> AppliedStudent { get; set; }
        public DbSet<AttachDoc> AttachDocs { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        #endregion

        #region B
        public DbSet<BloodGroup> BloodGroup { get; set; }
        #endregion

        #region C
        public DbSet<ClassFeeList> ClassFeeList { get; set; }
        public DbSet<Chapter> Chapters { get; set; }
        public DbSet<ClaimStores> ClaimStores { get; set; }
        public DbSet<ClassRoom> ClassRooms { get; set; }
        public DbSet<ClassRoutine> ClassRoutines { get; set; }
        public DbSet<ClassPeriods> ClassPeriods { get; set; }

        #endregion

        #region D
        public DbSet<Designation> Designation { get; set; }
        public DbSet<DesignationType> DesignationType { get; set; }
        public DbSet<District> District { get; set; }
        public DbSet<Division> Division { get; set; }
        public DbSet<Days> Days { get; set; }
        #endregion

        #region E
        public DbSet<Employee> Employee { get; set; }
        public DbSet<EmployeeActivateHist> EmployeeActivateHists { get; set; }
        public DbSet<EmpType> EmpType { get; set; }
        public DbSet<ExamResult> ExamResults { get; set; }
        public DbSet<ExamResultDetail> ExamResultDetails { get; set; }
        #endregion

        #region F
        #endregion

        #region G
        public DbSet<Gender> Gender { get; set; }
        public DbSet<GradingTable> GradingTables { get; set; }
        public DbSet<GradingTableHist> GradingTableHists { get; set; }
        #endregion

        #region I
        public DbSet<Institute> Institute { get; set; }
        public DbSet<InstituteLink> InstituteLinks { get; set; }
        #endregion

        #region L
        public DbSet<Log> Logs { get; set; }
        #endregion

        #region M
        public DbSet<MobileDeviceToken> MobileDeviceTokens { get; set; }
        public DbSet<MobileNotice> MobileNotices { get; set; }
        public DbSet<MobileSlider> MobileSliders { get; set; }
        #endregion

        #region N
        public DbSet<Nationality> Nationality { get; set; }
        public DbSet<NotificationEvent> NotificationEvents { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<UserNotification> UserNotifications { get; set; }

        #region Online Admission
        public DbSet<AdmissionSetting> AdmissionSettings { get; set; }
        public DbSet<AdmissionSession> AdmissionSessions { get; set; }
        public DbSet<AdmissionProgram> AdmissionPrograms { get; set; }
        public DbSet<AdmissionDocumentRequirement> AdmissionDocumentRequirements { get; set; }
        public DbSet<AdmissionGuardianAccount> AdmissionGuardianAccounts { get; set; }
        public DbSet<AdmissionApplication> AdmissionApplications { get; set; }
        public DbSet<AdmissionApplicationDocument> AdmissionApplicationDocuments { get; set; }
        public DbSet<AdmissionPayment> AdmissionPayments { get; set; }
        public DbSet<AdmissionApplicationHistory> AdmissionApplicationHistories { get; set; }
        #endregion
        #endregion

        #region O
        public DbSet<OffDay> OffDays { get; set; }
        public DbSet<OffDayType> OffDayTypes { get; set; }
        #endregion

        #region P
        public DbSet<ParamBusConfig> ParamBusConfigs { get; set; }
        public DbSet<PhoneSMS> PhoneSMS { get; set; }
        public DbSet<ProjectModule> ProjectModules { get; set; }
        public DbSet<ProjectSubModule> ProjectSubModules { get; set; }
        #endregion

        #region Q
        public DbSet<QuestionFormat> QuestionFormats { get; set; }
        public DbSet<QuestionDetails> QuestionDetails { get; set; }
        public DbSet<Question> Questions { get; set; }
        #endregion

        #region R
        public DbSet<Religion> Religion { get; set; }
        #endregion

        #region S
        public DbSet<SetupMobileSMS> SetupMobileSMSs { get; set; }
        public DbSet<Student> Student { get; set; }
        public DbSet<StudentFeeHead> StudentFeeHead { get; set; }
        public DbSet<StudentPayment> StudentPayment { get; set; }
        public DbSet<StudentPaymentDetails> StudentPaymentDetails { get; set; }
        public DbSet<StudentActivateHist> StudentActivateHists { get; set; }
        public DbSet<StudentFeeAllocation> StudentFeeAllocations { get; set; }
        public DbSet<StudentCertificate> StudentCertificates { get; set; }
        public DbSet<SubjectEnrollment> SubjectEnrollments { get; set; }
        public DbSet<SubjectEnrollmentDetail> SubjectEnrollmentDetails { get; set; }
        #endregion

        #region T
        public DbSet<Tran_MachineRawPunch> Tran_MachineRawPunch { get; set; }
        public DbSet<TeacherSubjectMap> TeacherSubjectMaps { get; set; }
        public DbSet<ClassTeacherAssignment> ClassTeacherAssignments { get; set; }
        #endregion

        #region A_M
        public DbSet<AttendanceMachine> AttendanceMachines { get; set; }

        public DbSet<Ticket> Tickets { get; set; }

        public DbSet<TicketComment> TicketComments { get; set; }

        public DbSet<TicketAttachment> TicketAttachments { get; set; }
        #endregion

        #region U
        public DbSet<Upazila> Upazila { get; set; }
        #endregion

        #region Accounting (Finance > Accounts / Expenses)
        public DbSet<SMS.Entities.Accounting.AccountHead> AccountHeads { get; set; }
        public DbSet<SMS.Entities.Accounting.Voucher> Vouchers { get; set; }
        public DbSet<SMS.Entities.Accounting.VoucherLine> VoucherLines { get; set; }
        public DbSet<SMS.Entities.Accounting.AccountingSetting> AccountingSettings { get; set; }
        public DbSet<ExpenseType> ExpenseTypes { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<SMS.Entities.Donations.Donor> Donors { get; set; }
        public DbSet<SMS.Entities.Donations.DonationFund> DonationFunds { get; set; }
        public DbSet<SMS.Entities.Donations.Donation> Donations { get; set; }
        #endregion

        #region Inventory
        public DbSet<SMS.Entities.Security.GeoRestrictionSetting> GeoRestrictionSettings { get; set; }
        public DbSet<SMS.Entities.Security.TwoFactorSetting> TwoFactorSettings { get; set; }
        public DbSet<ReportSignature> ReportSignatures { get; set; }
        public DbSet<StudentClassHistory> StudentClassHistories { get; set; }
        public DbSet<SMS.Entities.Inventory.InventorySetting> InventorySettings { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryStore> InventoryStores { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryCategory> InventoryCategories { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryUnit> InventoryUnits { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryItem> InventoryItems { get; set; }
        public DbSet<SMS.Entities.Inventory.InventorySupplier> InventorySuppliers { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryDocument> InventoryDocuments { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryDocumentLine> InventoryDocumentLines { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryAttachment> InventoryAttachments { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryDocumentHistory> InventoryDocumentHistories { get; set; }
        public DbSet<SMS.Entities.Inventory.InventoryMovement> InventoryMovements { get; set; }
        #endregion

        #region Evaluation (Teacher / Employee Evaluation module)
        public DbSet<SMS.Entities.Evaluation.EvaluationTemplate> EvaluationTemplates { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationTemplateVersion> EvaluationTemplateVersions { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationCriterion> EvaluationCriteria { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationPeriod> EvaluationPeriods { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationPeriodCriterion> EvaluationPeriodCriteria { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationGroupWeight> EvaluationGroupWeights { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationEligibleVoter> EvaluationEligibleVoters { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationTarget> EvaluationTargets { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationBallotLedger> EvaluationBallotLedger { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationBallot> EvaluationBallots { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationBallotScore> EvaluationBallotScores { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationAttendanceSnapshot> EvaluationAttendanceSnapshots { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationAuthorityAssessment> EvaluationAuthorityAssessments { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationMonthlyResult> EvaluationMonthlyResults { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationMonthlyCriterionScore> EvaluationMonthlyCriterionScores { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationYearlyResult> EvaluationYearlyResults { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationPublication> EvaluationPublications { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationPublicationItem> EvaluationPublicationItems { get; set; }
        public DbSet<SMS.Entities.Evaluation.EvaluationAuditLog> EvaluationAuditLogs { get; set; }
        #endregion



        [NotMapped]
        public DbSet<RptStudentVM> RptStudentVMs { get; set; }

        [NotMapped]
        public DbSet<RptAdmitCardVM> RptAdmitCardVMs { get; set; }

        [NotMapped]
        public DbSet<AttendanceVM> AttendanceVMs { get; set; }

        [NotMapped]
        public DbSet<StudentPaymentSummeryVM> StudentPaymentSummeryVMs { get; set; }

        [NotMapped]
        public DbSet<StudentPaymentSummerySMS_VM> studentPaymentSummerySMS_VMs { get; set; }

        [NotMapped]
        public DbSet<rptStudentPaymentsVM> RptStudentPaymetnsVMs { get; set; }

        [NotMapped]
        public DbSet<RptStudentsPaymentVM> RptStudentsPaymetnsVMs { get; set; }
        [NotMapped]
        public DbSet<rptStudentPaymentsVM> RptS { get; set; }
        [NotMapped]
        public DbSet<RptDailyAttendaceVM> RptDailyAttendaceVMs { get; set; }
        [NotMapped]
        public DbSet<RptPaymentReceiptVM> RptPaymentReceiptVMs { get; set; }
        [NotMapped]
        public DbSet<StudentPaymentScheduleVM> StudentPaymentScheduleVMs { get; set; }
        [NotMapped]
        public DbSet<StudentPaymentSchedulePaidVM> StudentPaymentSchedulePaidVMs { get; set; }
        public DbSet<StudentListVM> StudentListVMs { get; set; }
        [NotMapped]
        public DbSet<SubjectWiseMarkSheetVM> SubjectWiseMarkSheetVMs { get; set; }
        [NotMapped]
        public DbSet<StudentWiseMarkSheetVM> StudentWiseMarkSheetVMs { get; set; }

        [NotMapped]
        public DbSet<PaidAmountResult> PaidAmountResults { get; set; }

        [NotMapped]
        public DbSet<PreviouisPaymentDetailsDto> PreviousPaymentsSummery { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ClaimStores>()
                .HasIndex(p => new { p.ClaimValue, p.ClaimType })
                .IsUnique(true);

            // Class teacher history. Deleting a class, section or employee must never wipe it
            // (and SQL Server rejects the multiple cascade paths anyway).
            // One history row per student and session (Students › Promotion).
            builder.Entity<StudentClassHistory>(e =>
            {
                e.HasIndex(h => new { h.StudentId, h.AcademicSessionId })
                    .IsUnique()
                    .HasDatabaseName("UX_StudentClassHistories_StudentSession");
                e.HasIndex(h => new { h.AcademicSessionId, h.AcademicClassId })
                    .HasDatabaseName("IX_StudentClassHistories_SessionClass");
            });

            builder.Entity<ClassTeacherAssignment>(e =>
            {
                e.HasOne(a => a.AcademicClass).WithMany().HasForeignKey(a => a.AcademicClassId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(a => a.AcademicSection).WithMany().HasForeignKey(a => a.AcademicSectionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(a => a.Employee).WithMany().HasForeignKey(a => a.EmployeeId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(a => new { a.AcademicClassId, a.AcademicSectionId, a.EndDate });
                e.HasIndex(a => new { a.EmployeeId, a.EndDate });
                // One current teacher per whole class, and one per section. Two filtered indexes
                // because PostgreSQL treats NULL section ids as distinct in a single unique index.
                // Double-quoted identifiers work on both providers.
                e.HasIndex(a => a.AcademicClassId).IsUnique()
                    .HasDatabaseName("UX_ClassTeacherAssignments_CurrentClass")
                    .HasFilter("\"EndDate\" IS NULL AND \"AcademicSectionId\" IS NULL");
                e.HasIndex(a => a.AcademicSectionId).IsUnique()
                    .HasDatabaseName("UX_ClassTeacherAssignments_CurrentSection")
                    .HasFilter("\"EndDate\" IS NULL AND \"AcademicSectionId\" IS NOT NULL");
            });

            // Accounting. Schema for existing databases: Resources/sql/Accounting_*.sql (same names).
            builder.Entity<SMS.Entities.Accounting.AccountHead>(e =>
            {
                e.HasIndex(a => a.Code).IsUnique().HasDatabaseName("UX_AccountHeads_Code");
                e.Property(a => a.OpeningBalance).HasPrecision(18, 2);
            });
            builder.Entity<SMS.Entities.Accounting.Voucher>(e =>
            {
                e.HasIndex(v => v.VoucherNo).IsUnique().HasDatabaseName("UX_Vouchers_VoucherNo");
                e.HasIndex(v => v.VoucherDate);
                // One voucher per source record (fee payment / expense), so automatic posting can never double-book.
                e.HasIndex(v => new { v.Source, v.SourceId }).IsUnique()
                    .HasDatabaseName("UX_Vouchers_Source")
                    .HasFilter("\"SourceId\" IS NOT NULL");
                e.Property(v => v.Amount).HasPrecision(18, 2);
                e.HasMany(v => v.Lines).WithOne(l => l.Voucher).HasForeignKey(l => l.VoucherId).OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<SMS.Entities.Accounting.VoucherLine>(e =>
            {
                e.HasOne(l => l.AccountHead).WithMany().HasForeignKey(l => l.AccountHeadId).OnDelete(DeleteBehavior.Restrict);
                e.Property(l => l.Debit).HasPrecision(18, 2);
                e.Property(l => l.Credit).HasPrecision(18, 2);
            });
            builder.Entity<SMS.Entities.Accounting.AccountingSetting>(e =>
            {
                e.HasOne<SMS.Entities.Accounting.AccountHead>().WithMany().HasForeignKey(a => a.FeeCashAccountId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne<SMS.Entities.Accounting.AccountHead>().WithMany().HasForeignKey(a => a.FeeIncomeAccountId).OnDelete(DeleteBehavior.Restrict);
            });
            builder.Entity<ExpenseType>(e =>
            {
                e.HasOne(t => t.AccountHead).WithMany().HasForeignKey(t => t.AccountHeadId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(t => t.ExpenseTypeName).IsUnique().HasDatabaseName("UX_ExpenseTypes_Name");
            });
            builder.Entity<Expense>(e =>
            {
                e.HasOne(x => x.ExpenseType).WithMany(t => t.Expenses).HasForeignKey(x => x.ExpenseTypeId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PaidFromAccount).WithMany().HasForeignKey(x => x.PaidFromAccountId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Voucher).WithMany().HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.ExpenseDate);
                e.Property(x => x.Amount).HasPrecision(18, 2);
            });

            // Donations. Schema for existing databases: Resources/sql/Donations_*.sql (same names).
            builder.Entity<SMS.Entities.Donations.Donor>(e =>
            {
                e.HasIndex(d => d.Code).IsUnique().HasDatabaseName("UX_Donors_Code");
                e.HasIndex(d => d.Name);
                e.Property(d => d.PriorDonations).HasPrecision(18, 2);
            });
            builder.Entity<SMS.Entities.Donations.DonationFund>(e =>
            {
                e.HasIndex(f => f.Name).IsUnique().HasDatabaseName("UX_DonationFunds_Name");
                e.HasOne(f => f.AccountHead).WithMany().HasForeignKey(f => f.AccountHeadId).OnDelete(DeleteBehavior.Restrict);
            });
            builder.Entity<SMS.Entities.Donations.Donation>(e =>
            {
                e.HasIndex(d => d.ReceiptNo).IsUnique().HasDatabaseName("UX_Donations_ReceiptNo");
                e.HasIndex(d => d.DonationDate);
                e.HasOne(d => d.Donor).WithMany().HasForeignKey(d => d.DonorId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(d => d.DonationFund).WithMany().HasForeignKey(d => d.DonationFundId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(d => d.ReceivedIntoAccount).WithMany().HasForeignKey(d => d.ReceivedIntoAccountId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(d => d.Voucher).WithMany().HasForeignKey(d => d.VoucherId).OnDelete(DeleteBehavior.Restrict);
                e.Property(d => d.Amount).HasPrecision(18, 2);
            });

            // Inventory. Schema for existing databases: Resources/sql/Inventory_*.sql (same names).
            builder.Entity<SMS.Entities.Inventory.InventorySetting>(e =>
            {
                e.HasOne<SMS.Entities.Accounting.AccountHead>().WithMany().HasForeignKey(s => s.PurchaseAccountId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne<SMS.Entities.Accounting.AccountHead>().WithMany().HasForeignKey(s => s.DefaultPaidFromAccountId).OnDelete(DeleteBehavior.Restrict);
            });
            builder.Entity<SMS.Entities.Inventory.InventoryStore>(e =>
                e.HasIndex(s => s.Name).IsUnique().HasDatabaseName("UX_InventoryStores_Name"));
            builder.Entity<SMS.Entities.Inventory.InventoryCategory>(e =>
                e.HasIndex(c => c.Name).IsUnique().HasDatabaseName("UX_InventoryCategories_Name"));
            builder.Entity<SMS.Entities.Inventory.InventoryUnit>(e =>
                e.HasIndex(u => u.Name).IsUnique().HasDatabaseName("UX_InventoryUnits_Name"));
            builder.Entity<SMS.Entities.Inventory.InventoryItem>(e =>
            {
                e.HasIndex(i => i.Code).IsUnique().HasDatabaseName("UX_InventoryItems_Code");
                e.HasOne(i => i.Category).WithMany().HasForeignKey(i => i.CategoryId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(i => i.Unit).WithMany().HasForeignKey(i => i.UnitId).OnDelete(DeleteBehavior.Restrict);
                e.Property(i => i.ReorderLevel).HasPrecision(18, 3);
            });
            builder.Entity<SMS.Entities.Inventory.InventorySupplier>(e =>
            {
                e.HasIndex(s => s.Name).IsUnique().HasDatabaseName("UX_InventorySuppliers_Name");
                e.Property(s => s.OpeningDue).HasPrecision(18, 2);
            });
            builder.Entity<SMS.Entities.Inventory.InventoryDocument>(e =>
            {
                e.HasIndex(d => d.DocNo).IsUnique().HasDatabaseName("UX_InventoryDocuments_DocNo");
                e.HasIndex(d => new { d.DocType, d.DocDate });
                e.HasOne(d => d.Store).WithMany().HasForeignKey(d => d.StoreId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(d => d.ToStore).WithMany().HasForeignKey(d => d.ToStoreId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(d => d.Supplier).WithMany().HasForeignKey(d => d.SupplierId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(d => d.Employee).WithMany().HasForeignKey(d => d.EmployeeId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne<SMS.Entities.Accounting.AccountHead>().WithMany().HasForeignKey(d => d.PaidFromAccountId).OnDelete(DeleteBehavior.Restrict);
                e.Property(d => d.TotalAmount).HasPrecision(18, 2);
                e.Property(d => d.PaidAmount).HasPrecision(18, 2);
                e.HasMany(d => d.Lines).WithOne(l => l.Document).HasForeignKey(l => l.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasMany(d => d.Attachments).WithOne(a => a.Document).HasForeignKey(a => a.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.HasMany(d => d.History).WithOne(h => h.Document).HasForeignKey(h => h.DocumentId).OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<SMS.Entities.Inventory.InventoryDocumentLine>(e =>
            {
                e.HasOne(l => l.Item).WithMany().HasForeignKey(l => l.ItemId).OnDelete(DeleteBehavior.Restrict);
                e.Property(l => l.Quantity).HasPrecision(18, 3);
                e.Property(l => l.UnitPrice).HasPrecision(18, 2);
                e.Property(l => l.Amount).HasPrecision(18, 2);
            });
            builder.Entity<SMS.Entities.Inventory.InventoryMovement>(e =>
            {
                e.HasOne(m => m.Document).WithMany().HasForeignKey(m => m.DocumentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(m => m.Item).WithMany().HasForeignKey(m => m.ItemId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(m => m.Store).WithMany().HasForeignKey(m => m.StoreId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(m => new { m.ItemId, m.StoreId });
                e.HasIndex(m => m.MovementDate);
                e.Property(m => m.Quantity).HasPrecision(18, 3);
                e.Property(m => m.Value).HasPrecision(18, 2);
            });

            builder.Entity<ProjectModule>()
                .HasIndex(p => new { p.ModuleName })
                .IsUnique(true);

            builder.Entity<Student>()
                .HasIndex(s => new { s.UniqueId, s.ClassRoll })
                .IsUnique(true);

            builder.Entity<ApplicationSettings>()
                .HasIndex(s => new { s.ShortName })
                .IsUnique(true);

            // Attendance and collection lookups by date; existing databases get these from
            // Resources/sql/PerformanceIndexes_*.sql (same names).
            builder.Entity<Tran_MachineRawPunch>()
                .HasIndex(p => p.PunchDatetime);

            builder.Entity<Tran_MachineRawPunch>()
                .HasIndex(p => new { p.CardNo, p.PunchDatetime });

            builder.Entity<StudentPayment>()
                .HasIndex(p => p.PaidDate);

            builder.Entity<MobileDeviceToken>()
                .HasIndex(t => t.Token)
                .IsUnique();

            builder.Entity<MobileDeviceToken>()
                .HasIndex(t => new { t.UserId, t.IsActive });

            builder.Entity<GradingTableHist>()
                .HasIndex(s => s.AcademicExamGroupId)
                .IsUnique();

            builder.Entity<ParamBusConfig>()
                .HasIndex(s => s.ParamSL)
                .IsUnique();

            builder.Entity<ParamBusConfig>()
                .HasIndex(s => s.ConfigName)
                .IsUnique();

            // Institute links: cascade-delete with the parent institute; the common lookup is
            // "this institute's links, in display order", so index the FK.
            builder.Entity<InstituteLink>()
                .HasOne(l => l.Institute).WithMany().HasForeignKey(l => l.InstituteId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<InstituteLink>()
                .HasIndex(l => new { l.InstituteId, l.DisplayOrder });

            // Certificates must survive a student delete (official records), so restrict the FK.
            builder.Entity<StudentCertificate>()
                .HasOne(c => c.Student).WithMany().HasForeignKey(c => c.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AttendanceVM>(entity => entity.HasNoKey());
            builder.Entity<StudentPaymentSummeryVM>(entity => entity.HasNoKey());
            builder.Entity<StudentPaymentSummerySMS_VM>(entity => entity.HasNoKey());
            builder.Entity<RptStudentVM>().ToView(nameof(RptStudentVMs)).HasNoKey();
            builder.Entity<rptStudentPaymentsVM>().ToView(nameof(RptStudentPaymetnsVMs)).HasNoKey();
            builder.Entity<RptAdmitCardVM>().ToView(nameof(RptAdmitCardVMs)).HasNoKey();
            builder.Entity<RptStudentsPaymentVM>().ToView(nameof(RptStudentsPaymetnsVMs)).HasNoKey();
            builder.Entity<RptDailyAttendaceVM>().ToView(nameof(RptDailyAttendaceVMs)).HasNoKey();
            builder.Entity<StudentListVM>().ToView(nameof(StudentListVMs)).HasNoKey();
            builder.Entity<RptPaymentReceiptVM>().ToView(nameof(RptPaymentReceiptVMs)).HasNoKey();
            builder.Entity<StudentPaymentScheduleVM>().ToView(nameof(StudentPaymentScheduleVMs)).HasNoKey();
            builder.Entity<StudentPaymentSchedulePaidVM>().ToView(nameof(StudentPaymentSchedulePaidVMs)).HasNoKey();
            builder.Entity<SubjectWiseMarkSheetVM>().ToView(nameof(SubjectWiseMarkSheetVMs)).HasNoKey();
            builder.Entity<StudentWiseMarkSheetVM>().ToView(nameof(StudentWiseMarkSheetVMs)).HasNoKey();
            builder.Entity<PaidAmountResult>().ToView(nameof(PaidAmountResults)).HasNoKey();
            builder.Entity<PreviouisPaymentDetailsDto>().ToView(nameof(PreviousPaymentsSummery)).HasNoKey();

            builder.Entity<Employee>(entity =>
            {
                entity.HasOne(e => e.PresentDistrict)
                    .WithMany()
                    .HasForeignKey(e => e.PresentDistrictId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentDistrict)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentDistrictId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PresentDivision)
                    .WithMany()
                    .HasForeignKey(e => e.PresentDivisionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentDivision)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentDivisionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PresentUpazila)
                    .WithMany()
                    .HasForeignKey(e => e.PresentUpazilaId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentUpazila)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentUpazilaId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Student>(entity =>
            {
                entity.HasOne(e => e.PresentDistrict)
                    .WithMany()
                    .HasForeignKey(e => e.PresentDistrictId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentDistrict)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentDistrictId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PresentDivision)
                    .WithMany()
                    .HasForeignKey(e => e.PresentDivisionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentDivision)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentDivisionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PresentUpazila)
                    .WithMany()
                    .HasForeignKey(e => e.PresentUpazilaId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentUpazila)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentUpazilaId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<AppliedStudent>(entity =>
            {
                entity.HasOne(e => e.PresentDistrict)
                    .WithMany()
                    .HasForeignKey(e => e.PresentDistrictId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentDistrict)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentDistrictId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PresentDivision)
                    .WithMany()
                    .HasForeignKey(e => e.PresentDivisionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentDivision)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentDivisionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PresentUpazila)
                    .WithMany()
                    .HasForeignKey(e => e.PresentUpazilaId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.PermanentUpazila)
                    .WithMany()
                    .HasForeignKey(e => e.PermanentUpazilaId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            ConfigureOnlineAdmission(builder);
            ConfigureEvaluation(builder);

            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                foreach (var foreignKey in entityType.GetForeignKeys())
                {
                    if (foreignKey.DeleteBehavior == DeleteBehavior.Cascade)
                    {
                        foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
                    }
                }
            }

        }
    
        /// <summary>
        /// Online Admission tables. Kept in step with Resources/sql/OnlineAdmission_*.sql, which
        /// creates the same schema on existing databases (startup only runs EnsureCreated).
        /// </summary>
        private static void ConfigureOnlineAdmission(ModelBuilder builder)
        {
            builder.Entity<AdmissionSession>(e =>
            {
                e.HasOne(x => x.AcademicSession).WithMany().HasForeignKey(x => x.AcademicSessionId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.Status);
            });

            builder.Entity<AdmissionProgram>(e =>
            {
                e.HasOne(x => x.AdmissionSession).WithMany(s => s.Programs).HasForeignKey(x => x.AdmissionSessionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.AcademicClass).WithMany().HasForeignKey(x => x.AcademicClassId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.AdmissionFeeHead).WithMany().HasForeignKey(x => x.AdmissionFeeHeadId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.AdmissionFeeAmount).HasPrecision(18, 2);
                e.Property(x => x.MinPreviousGpa).HasPrecision(4, 2);
                // A class can be offered only once per admission session.
                e.HasIndex(x => new { x.AdmissionSessionId, x.AcademicClassId }).IsUnique();
            });

            builder.Entity<AdmissionDocumentRequirement>(e =>
            {
                e.HasOne(x => x.AdmissionSession).WithMany(s => s.DocumentRequirements).HasForeignKey(x => x.AdmissionSessionId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<AdmissionGuardianAccount>(e =>
            {
                e.HasIndex(x => x.MobileNumber).IsUnique();
            });

            builder.Entity<AdmissionApplication>(e =>
            {
                e.HasOne(x => x.AdmissionSession).WithMany().HasForeignKey(x => x.AdmissionSessionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.AdmissionProgram).WithMany().HasForeignKey(x => x.AdmissionProgramId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.GuardianAccount).WithMany().HasForeignKey(x => x.GuardianAccountId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Gender).WithMany().HasForeignKey(x => x.GenderId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Religion).WithMany().HasForeignKey(x => x.ReligionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Nationality).WithMany().HasForeignKey(x => x.NationalityId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.BloodGroup).WithMany().HasForeignKey(x => x.BloodGroupId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PresentDivision).WithMany().HasForeignKey(x => x.PresentDivisionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PresentDistrict).WithMany().HasForeignKey(x => x.PresentDistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PresentUpazila).WithMany().HasForeignKey(x => x.PresentUpazilaId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PermanentDivision).WithMany().HasForeignKey(x => x.PermanentDivisionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PermanentDistrict).WithMany().HasForeignKey(x => x.PermanentDistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.PermanentUpazila).WithMany().HasForeignKey(x => x.PermanentUpazilaId).OnDelete(DeleteBehavior.Restrict);

                e.Property(x => x.AmountDue).HasPrecision(18, 2);
                e.Property(x => x.AmountPaid).HasPrecision(18, 2);
                e.Property(x => x.PreviousGpa).HasPrecision(4, 2);

                // Both unique on nullable columns: SQL Server filters out NULLs automatically,
                // PostgreSQL treats NULLs as distinct - so drafts / unenrolled rows never clash.
                e.HasIndex(x => x.ApplicationNo).IsUnique();
                e.HasIndex(x => x.StudentId).IsUnique();
                e.HasIndex(x => new { x.AdmissionSessionId, x.Status });
                e.HasIndex(x => x.GuardianAccountId);
                e.HasIndex(x => x.BirthCertificateNo);
            });

            builder.Entity<AdmissionApplicationDocument>(e =>
            {
                e.HasOne(x => x.AdmissionApplication).WithMany(a => a.Documents).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.AdmissionDocumentRequirement).WithMany().HasForeignKey(x => x.AdmissionDocumentRequirementId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<AdmissionPayment>(e =>
            {
                e.HasOne(x => x.AdmissionApplication).WithMany(a => a.Payments).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.Amount).HasPrecision(18, 2);
                e.Property(x => x.VerifiedAmount).HasPrecision(18, 2);
                e.HasIndex(x => x.ReceiptNo).IsUnique();
                e.HasIndex(x => x.GatewayTransactionId).IsUnique();
                e.HasIndex(x => x.Status);
            });

            builder.Entity<AdmissionApplicationHistory>(e =>
            {
                e.HasOne(x => x.AdmissionApplication).WithMany(a => a.History).HasForeignKey(x => x.AdmissionApplicationId).OnDelete(DeleteBehavior.Restrict);
            });
        }

        /// <summary>
        /// Teacher / Employee Evaluation module. Kept in step with Resources/sql/Evaluation_*.sql,
        /// which creates the same schema on existing databases (startup only runs EnsureCreated).
        /// Only provider-neutral unique indexes are declared here (all-integer columns, or integer
        /// filter predicates) so the single EF model emits valid DDL on both SQL Server and
        /// PostgreSQL. The one-vote-per-target rule is enforced by the DB (not just app code) via the
        /// unique index on the ballot ledger; the anonymous ballot is intentionally not joinable to it.
        /// </summary>
        private static void ConfigureEvaluation(ModelBuilder builder)
        {
            builder.Entity<SMS.Entities.Evaluation.EvaluationTemplateVersion>(e =>
            {
                e.HasOne(x => x.EvaluationTemplate).WithMany(t => t.Versions)
                    .HasForeignKey(x => x.EvaluationTemplateId).OnDelete(DeleteBehavior.Restrict);
                // One "current" version per template is enforced in the manager's serializable
                // transaction; a boolean filtered unique index is not provider-neutral.
                e.HasIndex(x => new { x.EvaluationTemplateId, x.IsCurrent });
                e.HasIndex(x => new { x.EvaluationTemplateId, x.VersionNumber }).IsUnique();
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationCriterion>(e =>
            {
                e.HasOne(x => x.EvaluationTemplateVersion).WithMany(v => v.Criteria)
                    .HasForeignKey(x => x.EvaluationTemplateVersionId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.WeightPercent).HasPrecision(5, 2);
                e.HasIndex(x => new { x.EvaluationTemplateVersionId, x.DisplayOrder });
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationPeriod>(e =>
            {
                e.HasOne(x => x.AcademicSession).WithMany().HasForeignKey(x => x.AcademicSessionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationTemplate).WithMany().HasForeignKey(x => x.EvaluationTemplateId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationTemplateVersion).WithMany().HasForeignKey(x => x.EvaluationTemplateVersionId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.VotingWeightPercent).HasPrecision(5, 2);
                e.Property(x => x.AttendanceWeightPercent).HasPrecision(5, 2);
                e.Property(x => x.ManagementWeightPercent).HasPrecision(5, 2);
                e.HasIndex(x => new { x.AcademicSessionId, x.Year, x.Month });
                e.HasIndex(x => x.Status);
                // At most one non-cancelled period per (session, year, month). Integer filter is valid
                // on both providers (double quotes require QUOTED_IDENTIFIER ON, which the app sets).
                e.HasIndex(x => new { x.AcademicSessionId, x.Year, x.Month }).IsUnique()
                    .HasDatabaseName("UX_EvaluationPeriods_SessionYearMonth_Active")
                    .HasFilter("\"Status\" <> 9");
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationPeriodCriterion>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany(p => p.Criteria)
                    .HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.WeightPercent).HasPrecision(5, 2);
                e.HasIndex(x => new { x.EvaluationPeriodId, x.DisplayOrder });
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationGroupWeight>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany(p => p.GroupWeights)
                    .HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.WeightPercent).HasPrecision(5, 2);
                e.HasIndex(x => new { x.EvaluationPeriodId, x.VoterType }).IsUnique();
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationEligibleVoter>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany().HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.EvaluationPeriodId, x.VoterType, x.VoterReferenceId }).IsUnique();
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationTarget>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany().HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.EvaluationPeriodId, x.EmployeeId }).IsUnique();
                e.HasIndex(x => new { x.EvaluationPeriodId, x.TargetType });
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationBallotLedger>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany().HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationTarget).WithMany().HasForeignKey(x => x.EvaluationTargetId).OnDelete(DeleteBehavior.Restrict);
                // THE duplicate-vote / self-enforcement guard, enforced by the database itself.
                e.HasIndex(x => new { x.EvaluationPeriodId, x.EvaluationTargetId, x.VoterType, x.VoterReferenceId })
                    .IsUnique().HasDatabaseName("UX_EvaluationBallotLedger_OneVote");
                e.HasIndex(x => new { x.EvaluationPeriodId, x.VoterType, x.VoterReferenceId });
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationBallot>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany().HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationTarget).WithMany().HasForeignKey(x => x.EvaluationTargetId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.EvaluationPeriodId, x.EvaluationTargetId });
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationBallotScore>(e =>
            {
                e.HasOne(x => x.EvaluationBallot).WithMany(b => b.Scores)
                    .HasForeignKey(x => x.EvaluationBallotId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationPeriodCriterion).WithMany()
                    .HasForeignKey(x => x.EvaluationPeriodCriterionId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.EvaluationBallotId, x.EvaluationPeriodCriterionId }).IsUnique();
                e.HasIndex(x => x.EvaluationPeriodCriterionId);
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationAttendanceSnapshot>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany().HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationTarget).WithMany().HasForeignKey(x => x.EvaluationTargetId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.AttendancePercent).HasPrecision(5, 2);
                e.Property(x => x.AttendanceScore).HasPrecision(9, 4);
                e.HasIndex(x => new { x.EvaluationPeriodId, x.EvaluationTargetId }).IsUnique();
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationAuthorityAssessment>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany().HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationTarget).WithMany().HasForeignKey(x => x.EvaluationTargetId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.Score).HasPrecision(9, 4);
                e.Property(x => x.MaxScore).HasPrecision(9, 4);
                e.HasIndex(x => new { x.EvaluationPeriodId, x.EvaluationTargetId }).IsUnique();
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationMonthlyResult>(e =>
            {
                e.HasOne(x => x.EvaluationPeriod).WithMany().HasForeignKey(x => x.EvaluationPeriodId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationTarget).WithMany().HasForeignKey(x => x.EvaluationTargetId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.VotingScore).HasPrecision(9, 4);
                e.Property(x => x.AttendanceScore).HasPrecision(9, 4);
                e.Property(x => x.ManagementScore).HasPrecision(9, 4);
                e.Property(x => x.CombinedScore).HasPrecision(9, 4);
                e.HasIndex(x => new { x.EvaluationPeriodId, x.EvaluationTargetId }).IsUnique();
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationMonthlyCriterionScore>(e =>
            {
                e.HasOne(x => x.EvaluationMonthlyResult).WithMany(r => r.CriterionScores)
                    .HasForeignKey(x => x.EvaluationMonthlyResultId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.EvaluationPeriodCriterion).WithMany()
                    .HasForeignKey(x => x.EvaluationPeriodCriterionId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.AverageScore).HasPrecision(9, 4);
                e.Property(x => x.WeightPercent).HasPrecision(5, 2);
                e.HasIndex(x => new { x.EvaluationMonthlyResultId, x.EvaluationPeriodCriterionId }).IsUnique();
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationYearlyResult>(e =>
            {
                e.HasOne(x => x.AcademicSession).WithMany().HasForeignKey(x => x.AcademicSessionId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.FinalScore).HasPrecision(9, 4);
                e.HasIndex(x => new { x.AcademicSessionId, x.Year, x.EmployeeId, x.ScoreType }).IsUnique();
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationPublication>(e =>
            {
                e.HasOne(x => x.AcademicSession).WithMany().HasForeignKey(x => x.AcademicSessionId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.IsPublished, x.Audience });
                e.HasIndex(x => new { x.AcademicSessionId, x.Year, x.Month });
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationPublicationItem>(e =>
            {
                e.HasOne(x => x.EvaluationPublication).WithMany(p => p.Items)
                    .HasForeignKey(x => x.EvaluationPublicationId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.Score).HasPrecision(9, 4);
                e.HasIndex(x => new { x.EvaluationPublicationId, x.Rank });
            });

            builder.Entity<SMS.Entities.Evaluation.EvaluationAuditLog>(e =>
            {
                e.HasIndex(x => new { x.EvaluationPeriodId, x.PerformedAt });
            });
        }
    }
}
