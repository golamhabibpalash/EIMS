using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using SMS.BLL.Contracts;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;

namespace SMS_App.Utilities.Evaluation;

public interface IEvaluationAutoCycle
{
    /// <summary>Lazily opens the current month and finalizes any ended months. Safe to call on every request.</summary>
    Task EnsureCurrentAsync(DateTime now);
}

/// <summary>
/// Makes the evaluation module run itself — no one "starts" a month. On any voter/results visit this:
///  • opens the current month's evaluation (from the admin's default active criteria template), and
///  • finalizes every ended month (close voting + calculate), so results appear automatically.
/// There is no background scheduler (Hangfire is off under multi-tenancy); this is lazy, idempotent
/// initialization driven by normal requests, like EnsureCreated for the schema. Admins only maintain
/// the criteria template; periods, open/close and results are automatic.
/// </summary>
public class EvaluationAutoCycle : IEvaluationAutoCycle
{
    /// <summary>Audit actor for everything the automatic cycle does.</summary>
    public const string SystemUser = "auto-evaluation";
    private const string TeacherRole = "Teacher";

    private readonly IEvaluationPeriodManager _periods;
    private readonly IEvaluationTemplateManager _templates;
    private readonly IEvaluationResultManager _results;
    private readonly IAcademicSessionManager _sessions;
    private readonly UserManager<ApplicationUser> _users;

    public EvaluationAutoCycle(IEvaluationPeriodManager periods, IEvaluationTemplateManager templates,
        IEvaluationResultManager results, IAcademicSessionManager sessions, UserManager<ApplicationUser> users)
    {
        _periods = periods; _templates = templates; _results = results; _sessions = sessions; _users = users;
    }

    public async Task EnsureCurrentAsync(DateTime now)
    {
        var session = await _sessions.GetCurrentAcademicSessionAsync();
        if (session == null) return;

        var version = await PickDefaultVersionAsync();
        if (version == null) return; // admin has not set up any criteria yet — nothing to run

        var teacherIds = await TeacherIdsAsync();
        var periods = await _periods.GetPeriodsAsync(session.Id, null, null);

        // Finalize months that have ended: close voting, then calculate (results become visible).
        foreach (var p in periods.Where(p => IsPast(p, now)))
            await FinalizeAsync(p, teacherIds, now);

        // Ensure the current month is open for voting.
        var current = periods.FirstOrDefault(p => p.Year == now.Year && p.Month == now.Month);
        if (current == null)
        {
            var created = await _periods.CreateAsync(BuildModel(session.Id, version, now), teacherIds, SystemUser, now);
            if (created.Succeeded)
                await _periods.TransitionAsync(created.EntityId, (int)EvaluationPeriodStatus.Open, teacherIds, SystemUser, now);
        }
        else if (current.Status == (int)EvaluationPeriodStatus.Draft || current.Status == (int)EvaluationPeriodStatus.Scheduled)
        {
            await _periods.TransitionAsync(current.Id, (int)EvaluationPeriodStatus.Open, teacherIds, SystemUser, now);
        }
    }

    private static bool IsPast(EvaluationPeriod p, DateTime now) =>
        p.Year < now.Year || (p.Year == now.Year && p.Month < now.Month);

    private async Task FinalizeAsync(EvaluationPeriod p, ISet<int> teacherIds, DateTime now)
    {
        var status = (EvaluationPeriodStatus)p.Status;
        // Already finalized or cancelled — nothing to do (keeps this idempotent across requests).
        if (status is EvaluationPeriodStatus.Calculated or EvaluationPeriodStatus.Approved
            or EvaluationPeriodStatus.Published or EvaluationPeriodStatus.Cancelled)
            return;

        if (status is EvaluationPeriodStatus.Draft or EvaluationPeriodStatus.Scheduled or EvaluationPeriodStatus.Open)
            await _periods.TransitionAsync(p.Id, (int)EvaluationPeriodStatus.Closed, teacherIds, SystemUser, now);

        await _results.CalculateAsync(p.Id, SystemUser, now);
    }

    private async Task<EvaluationTemplateVersion> PickDefaultVersionAsync()
    {
        foreach (var t in await _templates.GetTemplatesAsync(includeInactive: false))
        {
            var version = await _templates.GetCurrentVersionAsync(t.Id);
            if (version?.Criteria != null && version.Criteria.Any())
                return version;
        }
        return null;
    }

    private async Task<ISet<int>> TeacherIdsAsync() =>
        (await _users.GetUsersInRoleAsync(TeacherRole))
            .Where(u => u.UserType == 'e' && u.ReferenceId > 0)
            .Select(u => u.ReferenceId)
            .ToHashSet();

    private static EvaluationPeriodEditModel BuildModel(int sessionId, EvaluationTemplateVersion version, DateTime now)
    {
        var start = new DateTime(now.Year, now.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var model = new EvaluationPeriodEditModel
        {
            AcademicSessionId = sessionId,
            Year = now.Year,
            Month = now.Month,
            Title = $"{start:MMMM yyyy} Evaluation",
            StartDate = start,
            EndDate = end,
            VotingOpensAt = start,
            VotingClosesAt = end.AddHours(23).AddMinutes(59),
            EvaluationTemplateId = version.EvaluationTemplateId,
            EvaluationTemplateVersionId = version.Id,
            ScoringPolicy = 1,
            MinParticipationThreshold = 1,
            EligibleStudentVoters = true,
            EligibleTeacherVoters = true,
            EligibleEmployeeVoters = true,
            IncludeTeacherTargets = true,
            IncludeEmployeeTargets = true,
            VotingWeightPercent = 100m,
            YearlyAggregationPolicy = 1,
            TieBreakPolicy = 1
        };
        model.GroupWeights[(int)EvaluationVoterType.Student] = 50m;
        model.GroupWeights[(int)EvaluationVoterType.Teacher] = 25m;
        model.GroupWeights[(int)EvaluationVoterType.Employee] = 25m;
        return model;
    }
}
