using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SMS.BLL.Contracts.Evaluation;
using SMS.DAL.Contracts.Evaluation;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Managers.Evaluation
{
    /// <summary>
    /// Builds immutable publication snapshots from approved/aggregated results and controls their
    /// visibility. A publication freezes its ranked items at build time, so later votes or
    /// recalculations never change what was published. Correcting a publication means creating a new
    /// one (optionally superseding the old), never mutating an existing snapshot's items.
    /// </summary>
    public class EvaluationPublicationManager : IEvaluationPublicationManager
    {
        private readonly IEvaluationPublicationRepository _publications;
        private readonly IEvaluationResultRepository _results;
        private readonly IEvaluationPeriodRepository _periods;
        private readonly IEvaluationAuditRepository _audit;

        public EvaluationPublicationManager(IEvaluationPublicationRepository publications, IEvaluationResultRepository results,
            IEvaluationPeriodRepository periods, IEvaluationAuditRepository audit)
        {
            _publications = publications; _results = results; _periods = periods; _audit = audit;
        }

        public Task<List<EvaluationPublication>> GetPublicationsAsync(bool publishedOnly) => _publications.GetPublicationsAsync(publishedOnly);
        public Task<EvaluationPublication> GetWithItemsAsync(int publicationId) => _publications.GetWithItemsAsync(publicationId);

        public async Task<List<EvaluationPublication>> GetVisibleAsync(int maxAudienceValue, DateTime now)
        {
            var list = await _publications.GetVisiblePublicationsAsync(maxAudienceValue);
            return list.Where(p => !p.PublishAt.HasValue || p.PublishAt.Value <= now).ToList();
        }

        public async Task<EvaluationOperationResult> CreateFromMonthlyAsync(EvaluationPublicationRequest r, string userId, DateTime now)
        {
            if (!r.EvaluationPeriodId.HasValue) return EvaluationOperationResult.Fail("Select a period.");
            var period = await _periods.GetByIdAsync(r.EvaluationPeriodId.Value);
            if (period == null) return EvaluationOperationResult.Fail("Period not found.");
            if (period.Status != (int)EvaluationPeriodStatus.Approved && period.Status != (int)EvaluationPeriodStatus.Published)
                return EvaluationOperationResult.Fail("Only approved results can be published.");

            var monthly = await _results.GetMonthlyResultsAsync(period.Id); // includes target snapshot
            var qualifying = monthly.Where(m => m.MeetsParticipationThreshold).ToList();
            if (r.TargetType.HasValue) qualifying = qualifying.Where(m => m.EvaluationTarget.TargetType == r.TargetType.Value).ToList();

            bool combined = r.ScoreType == (int)EvaluationPublicationScoreType.CombinedPerformanceScore;
            Func<EvaluationMonthlyResult, decimal?> score = m => combined ? m.CombinedScore : m.VotingScore;

            var ordered = qualifying.Where(m => score(m).HasValue)
                .OrderByDescending(m => score(m).Value).ThenByDescending(m => m.ValidBallotCount).ThenBy(m => m.EvaluationTargetId)
                .ToList();
            if (r.TopN.HasValue && r.TopN.Value > 0) ordered = ordered.Take(r.TopN.Value).ToList();
            if (ordered.Count == 0) return EvaluationOperationResult.Fail("There are no qualifying results to publish.");

            var publication = BuildPublication(r, period.AcademicSessionId, period.Year, period.Month, period.Id, userId, now);
            publication.Items = ordered.Select((m, i) => new EvaluationPublicationItem
            {
                Rank = i + 1,
                TargetType = m.EvaluationTarget.TargetType,
                EmployeeId = m.EvaluationTarget.EmployeeId,
                DisplayName = m.EvaluationTarget.EmployeeNameSnapshot,
                DesignationSnapshot = m.EvaluationTarget.DesignationSnapshot,
                PhotoSnapshot = m.EvaluationTarget.PhotoSnapshot,
                Score = r.ShowScores ? score(m) : null,
                ValidBallotCount = r.ShowScores ? m.ValidBallotCount : (int?)null
            }).ToList();

            await _publications.AddWithItemsAsync(publication);
            await Audit(publication, "CreateMonthly", userId, now);
            return EvaluationOperationResult.Ok("Publication created.", publication.Id);
        }

        public async Task<EvaluationOperationResult> CreateFromYearlyAsync(EvaluationPublicationRequest r, string userId, DateTime now)
        {
            var yearly = await _results.GetYearlyResultsAsync(r.AcademicSessionId, r.Year);
            var rows = yearly.Where(y => y.ScoreType == r.ScoreType && y.MonthsIncluded > 0).ToList();
            if (r.TargetType.HasValue) rows = rows.Where(y => y.TargetType == r.TargetType.Value).ToList();
            if (rows.Count == 0) return EvaluationOperationResult.Fail("No yearly results for that selection. Aggregate the year first.");

            var ordered = rows.OrderByDescending(y => y.FinalScore).ThenBy(y => y.EmployeeId).ToList();
            if (r.TopN.HasValue && r.TopN.Value > 0) ordered = ordered.Take(r.TopN.Value).ToList();

            var publication = BuildPublication(r, r.AcademicSessionId, r.Year, null, null, userId, now);
            publication.Items = ordered.Select((y, i) => new EvaluationPublicationItem
            {
                Rank = i + 1, TargetType = y.TargetType, EmployeeId = y.EmployeeId,
                DisplayName = y.EmployeeNameSnapshot, DesignationSnapshot = y.DesignationSnapshot,
                Score = r.ShowScores ? y.FinalScore : (decimal?)null
            }).ToList();

            await _publications.AddWithItemsAsync(publication);
            await Audit(publication, "CreateYearly", userId, now);
            return EvaluationOperationResult.Ok("Yearly publication created.", publication.Id);
        }

        public async Task<EvaluationOperationResult> PublishAsync(int publicationId, string userId, DateTime now)
        {
            var pub = await _publications.GetByIdAsync(publicationId);
            if (pub == null) return EvaluationOperationResult.Fail("Publication not found.");
            pub.IsPublished = true;
            pub.PublishedAt = now; pub.PublishedBy = userId;
            pub.UnpublishedAt = null;
            pub.EditedBy = userId; pub.EditedAt = now;
            if (!await _publications.UpdateAsync(pub)) return EvaluationOperationResult.Fail("Could not publish.");
            await Audit(pub, "Publish", userId, now);
            return EvaluationOperationResult.Ok("Published.", publicationId);
        }

        public async Task<EvaluationOperationResult> UnpublishAsync(int publicationId, string userId, DateTime now)
        {
            var pub = await _publications.GetByIdAsync(publicationId);
            if (pub == null) return EvaluationOperationResult.Fail("Publication not found.");
            pub.IsPublished = false;
            pub.UnpublishedAt = now;
            pub.EditedBy = userId; pub.EditedAt = now;
            if (!await _publications.UpdateAsync(pub)) return EvaluationOperationResult.Fail("Could not unpublish.");
            await Audit(pub, "Unpublish", userId, now);
            return EvaluationOperationResult.Ok("Unpublished.", publicationId);
        }

        private static EvaluationPublication BuildPublication(EvaluationPublicationRequest r, int sessionId, int year, int? month, int? periodId, string userId, DateTime now) =>
            new EvaluationPublication
            {
                Title = string.IsNullOrWhiteSpace(r.Title) ? "Evaluation Results" : r.Title.Trim(),
                Description = r.Description,
                AcademicSessionId = sessionId, Year = year, Month = month, EvaluationPeriodId = periodId,
                TargetType = r.TargetType, ScoreType = r.ScoreType, Audience = r.Audience,
                ShowScores = r.ShowScores, TopN = r.TopN,
                IsPublished = r.PublishNow, PublishAt = r.PublishAt,
                PublishedAt = r.PublishNow ? now : (DateTime?)null, PublishedBy = r.PublishNow ? userId : null,
                Version = 1, SnapshotAt = now,
                CreatedBy = userId, CreatedAt = now, EditedBy = userId, EditedAt = now
            };

        private Task Audit(EvaluationPublication pub, string action, string userId, DateTime now) =>
            _audit.AppendAsync(new EvaluationAuditLog
            {
                EvaluationPeriodId = pub.EvaluationPeriodId, Action = action, EntityType = "Publication", EntityId = pub.Id,
                PerformedBy = userId, PerformedAt = now, Details = pub.Title
            });
    }
}
