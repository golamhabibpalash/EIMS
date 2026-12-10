using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SMS.BLL.Managers.Evaluation;
using SMS.DAL.Repositories.Evaluation;
using SMS.DB;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;
using Xunit;

namespace SMS.Tests.Evaluation
{
    /// <summary>
    /// Voting rules enforced by EvaluationVotingManager: eligibility, open window, self-vote,
    /// duplicate, score range, and the ledger/ballot separation that keeps a vote anonymous.
    /// (The DB unique index is the concurrency backstop; InMemory cannot exercise it, so the
    /// manager-level duplicate guard is what these tests cover.)
    /// </summary>
    public class EvaluationVotingTests
    {
        private const int PeriodId = 1, TeacherTarget = 1, OtherTarget = 2, CritId = 10;
        private const int RahimEmp = 101, KarimEmp = 102, StudentRef = 500;
        private static readonly DateTime Now = new(2026, 12, 9, 10, 0, 0);

        private readonly ApplicationDbContext _db;
        private readonly EvaluationVotingManager _mgr;

        public EvaluationVotingTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);

            _db.EvaluationPeriods.Add(new EvaluationPeriod
            {
                Id = PeriodId, AcademicSessionId = 1, Year = 2026, Month = 12, Title = "December",
                Status = (int)EvaluationPeriodStatus.Open,
                VotingOpensAt = Now.AddDays(-1), VotingClosesAt = Now.AddDays(1),
                EvaluationTemplateId = 1, EvaluationTemplateVersionId = 1
            });
            _db.EvaluationTargets.AddRange(
                new EvaluationTarget { Id = TeacherTarget, EvaluationPeriodId = PeriodId, EmployeeId = RahimEmp, TargetType = (int)EvaluationTargetType.Teacher, EmployeeNameSnapshot = "Rahim", IsActiveSnapshot = true },
                new EvaluationTarget { Id = OtherTarget, EvaluationPeriodId = PeriodId, EmployeeId = KarimEmp, TargetType = (int)EvaluationTargetType.Teacher, EmployeeNameSnapshot = "Karim", IsActiveSnapshot = true });
            _db.EvaluationPeriodCriteria.Add(new EvaluationPeriodCriterion
            {
                Id = CritId, EvaluationPeriodId = PeriodId, Name = "Teaching", MinScore = 1, MaxScore = 10,
                IsRequired = true, AppliesToTeachers = true, AppliesToEmployees = true,
                AppliesToStudentVoters = true, AppliesToTeacherVoters = true, AppliesToEmployeeVoters = true, DisplayOrder = 1
            });
            _db.EvaluationEligibleVoters.AddRange(
                new EvaluationEligibleVoter { Id = 1, EvaluationPeriodId = PeriodId, VoterType = (int)EvaluationVoterType.Student, VoterReferenceId = StudentRef, IsEligible = true, SnapshotAt = Now },
                new EvaluationEligibleVoter { Id = 2, EvaluationPeriodId = PeriodId, VoterType = (int)EvaluationVoterType.Teacher, VoterReferenceId = RahimEmp, IsEligible = true, SnapshotAt = Now });
            _db.SaveChanges();
            _db.ChangeTracker.Clear();

            _mgr = new EvaluationVotingManager(new EvaluationPeriodRepository(_db), new EvaluationBallotRepository(_db));
        }

        private BallotSubmission Ballot(int target, int score = 8) =>
            new() { PeriodId = PeriodId, TargetId = target, Scores = new Dictionary<int, int> { { CritId, score } } };

        [Fact]
        public async Task A_student_can_submit_once_and_the_ballot_holds_no_voter_reference()
        {
            var r = await _mgr.SubmitAsync(Ballot(TeacherTarget), 's', StudentRef, Now);
            Assert.True(r.Succeeded);

            var ledger = Assert.Single(_db.EvaluationBallotLedger.AsNoTracking().ToList());
            Assert.Equal(StudentRef, ledger.VoterReferenceId);           // ledger knows the voter
            var ballot = Assert.Single(_db.EvaluationBallots.AsNoTracking().ToList());
            Assert.Equal((int)EvaluationVoterType.Student, ballot.VoterGroup); // only a coarse group, no voter id
            Assert.Single(_db.EvaluationBallotScores.AsNoTracking().Where(s => s.EvaluationBallotId == ballot.Id).ToList());
        }

        [Fact]
        public async Task A_voter_cannot_submit_twice_for_the_same_target()
        {
            Assert.True((await _mgr.SubmitAsync(Ballot(TeacherTarget), 's', StudentRef, Now)).Succeeded);
            var second = await _mgr.SubmitAsync(Ballot(TeacherTarget), 's', StudentRef, Now);
            Assert.False(second.Succeeded);
            Assert.Single(_db.EvaluationBallotLedger.AsNoTracking().ToList());
        }

        [Fact]
        public async Task An_employee_cannot_evaluate_themselves()
        {
            // Rahim (emp 101) is both an eligible teacher voter and target 1.
            var r = await _mgr.SubmitAsync(Ballot(TeacherTarget), 'e', RahimEmp, Now);
            Assert.False(r.Succeeded);
            Assert.Contains("yourself", r.Message);
        }

        [Fact]
        public async Task An_employee_can_evaluate_a_different_colleague()
        {
            var r = await _mgr.SubmitAsync(Ballot(OtherTarget), 'e', RahimEmp, Now);
            Assert.True(r.Succeeded);
        }

        [Fact]
        public async Task An_ineligible_voter_is_rejected()
        {
            var r = await _mgr.SubmitAsync(Ballot(TeacherTarget), 's', 999, Now);
            Assert.False(r.Succeeded);
            Assert.Empty(_db.EvaluationBallotLedger.AsNoTracking().ToList());
        }

        [Fact]
        public async Task Voting_outside_the_window_is_rejected()
        {
            var r = await _mgr.SubmitAsync(Ballot(TeacherTarget), 's', StudentRef, Now.AddDays(5));
            Assert.False(r.Succeeded);
        }

        [Fact]
        public async Task A_score_out_of_range_is_rejected()
        {
            var r = await _mgr.SubmitAsync(Ballot(TeacherTarget, score: 11), 's', StudentRef, Now);
            Assert.False(r.Succeeded);
            Assert.Empty(_db.EvaluationBallotLedger.AsNoTracking().ToList());
        }
    }
}
