using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.BLL.Contracts.Evaluation;
using SMS.BLL.Managers.Evaluation;
using SMS.Entities;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;
using SMS_App.Areas.API.Models;
using SMS_App.Utilities.Institutes;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Areas.API.Controllers;

/// <summary>
/// Mobile voting endpoints for the Teacher/Employee Evaluation module: the JWT counterpart that
/// projects <see cref="IEvaluationVotingManager"/> to the SchoolBD Flutter app. Every eligibility,
/// window, self-vote, duplicate and score rule stays in the manager; this controller only resolves
/// the signed-in account to a voter (userType + reference id) and shapes the JSON. It never returns
/// any target's score — the manager has no such method — so the anonymity guarantee is preserved.
/// Voting needs no claim: any authenticated student/employee in a period's frozen eligible list may
/// vote (the admin/results screens are gated separately by the Evaluation policies).
/// </summary>
[Area("API")]
[Route("API/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class EvaluationController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEvaluationVotingManager _voting;
    private readonly IStudentManager _students;
    private readonly SMS_App.Utilities.Evaluation.IEvaluationAutoCycle _autoCycle;
    private readonly ILogger<EvaluationController> _logger;

    public EvaluationController(
        UserManager<ApplicationUser> userManager,
        IEvaluationVotingManager voting,
        IStudentManager students,
        SMS_App.Utilities.Evaluation.IEvaluationAutoCycle autoCycle,
        ILogger<EvaluationController> logger)
    {
        _userManager = userManager;
        _voting = voting;
        _students = students;
        _autoCycle = autoCycle;
        _logger = logger;
    }

    /// <summary>
    /// GET /API/Evaluation/current — the open period this voter can act on (with per-target
    /// completed/self flags and their own completed/pending counts), or HasActivePeriod=false when
    /// there is no open period or the caller is not an eligible voter.
    /// </summary>
    [HttpGet("current")]
    public async Task<IActionResult> Current()
    {
        var now = InstituteClock.Now();
        // Lazy, idempotent: open this month / finalize ended months, exactly like the web
        // MyEvaluations screen. There is no background scheduler, so without this a mobile-only
        // voter would never see a period until someone visited the web app that month.
        // Best-effort ONLY: this opportunistic maintenance (which may create periods and finalize
        // ended ones) must never break a voter's read. If it throws, log and still return the
        // current period below — an already-open period is readable regardless of the auto-cycle.
        try
        {
            await _autoCycle.EnsureCurrentAsync(now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Evaluation auto-cycle failed on the mobile current endpoint for {User}; serving the current period as-is",
                User.Identity?.Name);
        }

        var voter = await ResolveVoterAsync();
        if (voter == null) return Unauthorized();

        var view = await _voting.GetCurrentForVoterAsync(voter.Value.userType, voter.Value.referenceId, now);
        return Ok(view == null ? new EvaluationCurrentDto { HasActivePeriod = false } : MapCurrent(view));
    }

    /// <summary>
    /// GET /API/Evaluation/criteria?periodId=&amp;targetId= — the criteria to score for a target
    /// (shape only, no scores), filtered server-side to those that apply to this voter + target type.
    /// </summary>
    [HttpGet("criteria")]
    public async Task<IActionResult> Criteria(int periodId, int targetId)
    {
        if (periodId <= 0 || targetId <= 0)
            return BadRequest(new { message = "Select a member to evaluate first." });

        var voter = await ResolveVoterAsync();
        if (voter == null) return Unauthorized();

        var list = await _voting.GetTargetCriteriaAsync(periodId, targetId, voter.Value.userType, voter.Value.referenceId);
        return Ok(new EvaluationCriteriaDto
        {
            PeriodId = periodId,
            TargetId = targetId,
            Criteria = list.Select(c => new EvaluationCriterionDto
            {
                Id = c.PeriodCriterionId,
                Name = c.Name,
                Description = c.Description,
                MinScore = c.MinScore,
                MaxScore = c.MaxScore,
                IsRequired = c.IsRequired,
            }).ToList(),
        });
    }

    /// <summary>
    /// POST /API/Evaluation/ballots — cast one anonymous ballot for one target. Business failures
    /// (already voted, closed window, not eligible, self, invalid/missing scores) come back as HTTP
    /// 200 with Succeeded=false and a safe message; the refreshed counts let the app reconcile a
    /// submission whose network result was uncertain without re-revealing anything.
    /// </summary>
    [HttpPost("ballots")]
    public async Task<IActionResult> Submit([FromBody] BallotSubmitRequest request)
    {
        if (request == null || request.PeriodId <= 0 || request.TargetId <= 0)
            return BadRequest(new BallotSubmitResultDto { Succeeded = false, Message = "Invalid submission." });

        var voter = await ResolveVoterAsync();
        if (voter == null) return Unauthorized();

        var now = InstituteClock.Now();
        var submission = new BallotSubmission
        {
            PeriodId = request.PeriodId,
            TargetId = request.TargetId,
            // Last score wins if a criterion is sent twice; the manager validates ranges + required.
            Scores = (request.Scores ?? new List<BallotScoreDto>())
                .Where(s => s != null)
                .GroupBy(s => s.CriterionId)
                .ToDictionary(g => g.Key, g => g.Last().Score),
        };

        EvaluationOperationResult result;
        try
        {
            result = await _voting.SubmitAsync(submission, voter.Value.userType, voter.Value.referenceId, now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Mobile evaluation submit failed for {User} target {TargetId} period {PeriodId}",
                User.Identity?.Name, request.TargetId, request.PeriodId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new BallotSubmitResultDto { Succeeded = false, Message = "Your evaluation could not be submitted. Please try again." });
        }

        var dto = new BallotSubmitResultDto { Succeeded = result.Succeeded, Message = result.Message };
        // Refresh participation counts so the app updates completed/pending immediately and can verify
        // an uncertain submit by re-reading rather than resubmitting a non-idempotent ballot.
        var refreshed = await _voting.GetCurrentForVoterAsync(voter.Value.userType, voter.Value.referenceId, now);
        if (refreshed != null)
        {
            var current = MapCurrent(refreshed);
            dto.TotalTargets = current.TotalTargets;
            dto.Completed = current.Completed;
            dto.Pending = current.Pending;
        }
        return Ok(dto);
    }

    private static EvaluationCurrentDto MapCurrent(VoterPeriodView v)
    {
        // Counts are over members the voter may actually evaluate — the self row is never votable.
        var votable = v.Targets.Where(t => !t.IsSelf).ToList();
        var completed = votable.Count(t => t.Completed);
        return new EvaluationCurrentDto
        {
            HasActivePeriod = true,
            Period = new EvaluationPeriodDto
            {
                Id = v.PeriodId,
                Title = v.Title,
                Month = v.Month,
                Year = v.Year,
                MonthName = MonthName(v.Month),
                VotingOpensAt = Iso(v.VotingOpensAt),
                VotingClosesAt = Iso(v.VotingClosesAt),
                IsOpenNow = v.VotingOpenNow,
            },
            TotalTargets = votable.Count,
            Completed = completed,
            Pending = votable.Count - completed,
            Targets = v.Targets.Select(t => new EvaluationTargetDto
            {
                TargetId = t.TargetId,
                TargetType = t.TargetType == (int)EvaluationTargetType.Teacher ? "teacher" : "employee",
                Name = t.Name,
                Designation = t.Designation,
                PhotoUrl = string.IsNullOrWhiteSpace(t.Photo) ? null : "/Images/Employee/photo/" + t.Photo,
                Completed = t.Completed,
                IsSelf = t.IsSelf,
            }).ToList(),
        };
    }

    private static string MonthName(int month) =>
        month is >= 1 and <= 12 ? CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month) : string.Empty;

    private static string Iso(DateTime value) => value.ToString("s", CultureInfo.InvariantCulture);

    /// <summary>
    /// Resolves the bearer account to a voter the manager understands: ('e', Employee.Id) for staff,
    /// ('s', Student.Id) for students. ReferenceId is Employee.Id for employees but is inconsistently
    /// the student's unique id or row id, so students are resolved the same way the student
    /// self-service controller does.
    /// </summary>
    private async Task<(char userType, int referenceId)?> ResolveVoterAsync()
    {
        var userId = _userManager.GetUserId(User);
        var user = string.IsNullOrEmpty(userId) ? null : await _userManager.FindByIdAsync(userId);
        if (user == null) return null;

        if (user.UserType == 'e')
            return ('e', user.ReferenceId);

        if (user.UserType == 's')
        {
            var student = await _students.GetStudentByUniqueIdAsync(user.ReferenceId.ToString())
                          ?? await _students.GetByIdAsync(user.ReferenceId);
            if (student == null) return null;
            return ('s', student.Id);
        }

        return null;
    }
}
