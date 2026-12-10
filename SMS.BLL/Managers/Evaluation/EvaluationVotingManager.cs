using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.BLL.Contracts.Evaluation;
using SMS.DAL.Contracts.Evaluation;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Managers.Evaluation
{
    public class EvaluationVotingManager : IEvaluationVotingManager
    {
        private readonly IEvaluationPeriodRepository _periods;
        private readonly IEvaluationBallotRepository _ballots;

        public EvaluationVotingManager(IEvaluationPeriodRepository periods, IEvaluationBallotRepository ballots)
        {
            _periods = periods;
            _ballots = ballots;
        }

        public async Task<VoterPeriodView> GetCurrentForVoterAsync(char userType, int referenceId, DateTime now)
        {
            var period = await FindCurrentOpenPeriodAsync(now);
            if (period == null) return null;

            var voters = await _periods.GetEligibleVotersAsync(period.Id);
            var mine = MatchVoter(voters, userType, referenceId);
            if (mine == null || !mine.IsEligible) return null; // not an eligible voter -> nothing to show

            var targets = await _periods.GetTargetsAsync(period.Id);
            var completed = await _ballots.GetCompletedTargetIdsAsync(period.Id, mine.VoterType, referenceId);

            var view = new VoterPeriodView
            {
                PeriodId = period.Id,
                Title = period.Title,
                Year = period.Year,
                Month = period.Month,
                VotingOpensAt = period.VotingOpensAt,
                VotingClosesAt = period.VotingClosesAt,
                VotingOpenNow = IsWindowOpen(period, now),
                TotalTargets = targets.Count
            };
            foreach (var t in targets)
            {
                bool isSelf = userType == 'e' && t.EmployeeId == referenceId;
                view.Targets.Add(new VoterTargetView
                {
                    TargetId = t.Id,
                    TargetType = t.TargetType,
                    Name = t.EmployeeNameSnapshot,
                    Designation = t.DesignationSnapshot,
                    Photo = t.PhotoSnapshot,
                    Completed = completed.Contains(t.Id),
                    IsSelf = isSelf
                });
            }
            view.CompletedTargets = view.Targets.Count(t => t.Completed);
            return view;
        }

        public async Task<List<VoterCriterionView>> GetTargetCriteriaAsync(int periodId, int targetId, char userType, int referenceId)
        {
            var voters = await _periods.GetEligibleVotersAsync(periodId);
            var mine = MatchVoter(voters, userType, referenceId);
            if (mine == null || !mine.IsEligible) return new List<VoterCriterionView>();

            var target = (await _periods.GetTargetsAsync(periodId)).FirstOrDefault(t => t.Id == targetId);
            if (target == null) return new List<VoterCriterionView>();

            var criteria = await _periods.GetPeriodCriteriaAsync(periodId);
            return criteria
                .Where(c => AppliesTo(c, target.TargetType, mine.VoterType))
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new VoterCriterionView
                {
                    PeriodCriterionId = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    MinScore = c.MinScore,
                    MaxScore = c.MaxScore,
                    IsRequired = c.IsRequired,
                    DisplayOrder = c.DisplayOrder
                }).ToList();
        }

        public async Task<EvaluationOperationResult> SubmitAsync(BallotSubmission submission, char userType, int referenceId, DateTime now)
        {
            if (submission == null || submission.PeriodId <= 0 || submission.TargetId <= 0)
                return EvaluationOperationResult.Fail("Invalid submission.");

            var period = await _periods.GetByIdAsync(submission.PeriodId);
            if (period == null) return EvaluationOperationResult.Fail("The evaluation period was not found.");
            if (period.Status != (int)EvaluationPeriodStatus.Open)
                return EvaluationOperationResult.Fail("This evaluation is not open for voting.");
            if (!IsWindowOpen(period, now))
                return EvaluationOperationResult.Fail("The voting window is closed.");

            var voters = await _periods.GetEligibleVotersAsync(period.Id);
            var mine = MatchVoter(voters, userType, referenceId);
            if (mine == null || !mine.IsEligible)
                return EvaluationOperationResult.Fail("You are not eligible to vote in this evaluation.");

            var target = (await _periods.GetTargetsAsync(period.Id)).FirstOrDefault(t => t.Id == submission.TargetId);
            if (target == null) return EvaluationOperationResult.Fail("The selected member is not part of this evaluation.");

            // Self-evaluation is never allowed.
            if (userType == 'e' && target.EmployeeId == referenceId)
                return EvaluationOperationResult.Fail("You cannot evaluate yourself.");

            if (await _ballots.HasVotedAsync(period.Id, target.Id, mine.VoterType, referenceId))
                return EvaluationOperationResult.Fail("You have already submitted an evaluation for this member.");

            // Validate the scores against the applicable criteria snapshot.
            var applicable = (await _periods.GetPeriodCriteriaAsync(period.Id))
                .Where(c => AppliesTo(c, target.TargetType, mine.VoterType)).ToList();
            if (applicable.Count == 0) return EvaluationOperationResult.Fail("There are no criteria to evaluate for this member.");

            var scores = submission.Scores ?? new Dictionary<int, int>();
            foreach (var c in applicable.Where(c => c.IsRequired))
                if (!scores.ContainsKey(c.Id))
                    return EvaluationOperationResult.Fail("Please score every required criterion.");

            var ballotScores = new List<EvaluationBallotScore>();
            foreach (var kv in scores)
            {
                var c = applicable.FirstOrDefault(x => x.Id == kv.Key);
                if (c == null) return EvaluationOperationResult.Fail("An invalid criterion was submitted.");
                if (kv.Value < c.MinScore || kv.Value > c.MaxScore)
                    return EvaluationOperationResult.Fail($"Scores for \"{c.Name}\" must be between {c.MinScore} and {c.MaxScore}.");
                ballotScores.Add(new EvaluationBallotScore { EvaluationPeriodCriterionId = c.Id, Score = kv.Value });
            }
            if (ballotScores.Count == 0) return EvaluationOperationResult.Fail("Please score at least one criterion.");

            var ledger = new EvaluationBallotLedger
            {
                EvaluationPeriodId = period.Id,
                EvaluationTargetId = target.Id,
                VoterType = mine.VoterType,
                VoterReferenceId = referenceId,
                SubmittedAt = now
            };
            var ballot = new EvaluationBallot
            {
                EvaluationPeriodId = period.Id,
                EvaluationTargetId = target.Id,
                VoterGroup = mine.VoterType,   // coarse bucket only; not an identity
                SubmittedAt = now,
                Scores = ballotScores
            };

            try
            {
                await _ballots.SubmitBallotAsync(ledger, ballot);
                return EvaluationOperationResult.Ok("Your evaluation has been submitted.");
            }
            catch (DbUpdateException)
            {
                // UX_EvaluationBallotLedger_OneVote: a concurrent submission won the race.
                return EvaluationOperationResult.Fail("You have already submitted an evaluation for this member.");
            }
        }

        private async Task<EvaluationPeriod> FindCurrentOpenPeriodAsync(DateTime now)
        {
            var open = await _periods.GetPeriodsAsync(null, null, (int)EvaluationPeriodStatus.Open);
            return open
                .OrderByDescending(p => IsWindowOpen(p, now))
                .ThenByDescending(p => p.Year).ThenByDescending(p => p.Month)
                .FirstOrDefault();
        }

        private static bool IsWindowOpen(EvaluationPeriod p, DateTime now) =>
            now >= p.VotingOpensAt && now <= p.VotingClosesAt;

        /// <summary>Finds the voter's frozen eligibility row (student by id; employee as teacher or other employee).</summary>
        private static EvaluationEligibleVoter MatchVoter(IEnumerable<EvaluationEligibleVoter> voters, char userType, int referenceId)
        {
            if (userType == 's')
                return voters.FirstOrDefault(v => v.VoterType == (int)EvaluationVoterType.Student && v.VoterReferenceId == referenceId);
            if (userType == 'e')
                return voters.FirstOrDefault(v => v.VoterReferenceId == referenceId &&
                    (v.VoterType == (int)EvaluationVoterType.Teacher || v.VoterType == (int)EvaluationVoterType.Employee));
            return null;
        }

        private static bool AppliesTo(EvaluationPeriodCriterion c, int targetTypeValue, int voterTypeValue)
        {
            bool targetOk = targetTypeValue == (int)EvaluationTargetType.Teacher ? c.AppliesToTeachers : c.AppliesToEmployees;
            bool voterOk =
                voterTypeValue == (int)EvaluationVoterType.Student ? c.AppliesToStudentVoters :
                voterTypeValue == (int)EvaluationVoterType.Teacher ? c.AppliesToTeacherVoters :
                c.AppliesToEmployeeVoters;
            return targetOk && voterOk;
        }
    }
}
