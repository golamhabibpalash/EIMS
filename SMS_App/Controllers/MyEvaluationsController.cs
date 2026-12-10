using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SMS.BLL.Contracts;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;
using SMS_App.Utilities.Institutes;
using SMS_App.ViewModels.Evaluation;

namespace SMS_App.Controllers;

/// <summary>
/// "My Evaluations": the web voting screen for the signed-in student/employee. It mirrors the mobile
/// API — every eligibility, window, self-vote, duplicate and score rule stays in the voting manager,
/// and no action ever shows any target's score. Needs no permission claim: a user may act only on a
/// period whose frozen eligible-voter list contains them.
/// </summary>
[Authorize]
public class MyEvaluationsController : Controller
{
    private readonly IEvaluationVotingManager _voting;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IStudentManager _students;
    private readonly SMS_App.Utilities.Evaluation.IEvaluationAutoCycle _autoCycle;
    private readonly IEvaluationPeriodManager _periods;
    private readonly IEvaluationResultManager _results;

    public MyEvaluationsController(IEvaluationVotingManager voting, UserManager<ApplicationUser> users, IStudentManager students,
        SMS_App.Utilities.Evaluation.IEvaluationAutoCycle autoCycle, IEvaluationPeriodManager periods, IEvaluationResultManager results)
    {
        _voting = voting; _users = users; _students = students; _autoCycle = autoCycle; _periods = periods; _results = results;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // Lazy: open this month / finalize ended months automatically, so no one has to "start" it.
        await _autoCycle.EnsureCurrentAsync(InstituteClock.Now());
        var voter = await ResolveVoterAsync();
        if (voter == null) return View((VoterPeriodView)null);
        var view = await _voting.GetCurrentForVoterAsync(voter.Value.userType, voter.Value.referenceId, InstituteClock.Now());
        return View(view);
    }

    /// <summary>A staff member's own month-by-month evaluation history (score + rank). Votes stay anonymous.</summary>
    [HttpGet]
    public async Task<IActionResult> History()
    {
        await _autoCycle.EnsureCurrentAsync(InstituteClock.Now());
        var rows = new List<MyEvaluationHistoryRow>();

        var userId = _users.GetUserId(User);
        var user = string.IsNullOrEmpty(userId) ? null : await _users.FindByIdAsync(userId);
        // Only employees/teachers are evaluated, so only they have a score history.
        if (user?.UserType == 'e' && user.ReferenceId > 0)
        {
            var empId = user.ReferenceId;
            var finalized = (await _periods.GetPeriodsAsync(null, null, null))
                .Where(p => p.Status >= (int)EvaluationPeriodStatus.Calculated && p.Status != (int)EvaluationPeriodStatus.Cancelled)
                .OrderByDescending(p => p.Year).ThenByDescending(p => p.Month);
            foreach (var p in finalized)
            {
                var mine = (await _results.GetMonthlyResultsAsync(p.Id))
                    .FirstOrDefault(r => r.EvaluationTarget != null && r.EvaluationTarget.EmployeeId == empId);
                if (mine != null)
                    rows.Add(new MyEvaluationHistoryRow
                    {
                        Year = p.Year, Month = p.Month, Title = p.Title,
                        Score = mine.VotingScore, Rank = mine.Rank,
                        ValidBallotCount = mine.ValidBallotCount, MeetsThreshold = mine.MeetsParticipationThreshold
                    });
            }
        }
        return View(rows);
    }

    [HttpGet]
    public async Task<IActionResult> Vote(int periodId, int targetId)
    {
        var voter = await ResolveVoterAsync();
        if (voter == null) return RedirectToAction(nameof(Index));

        var view = await _voting.GetCurrentForVoterAsync(voter.Value.userType, voter.Value.referenceId, InstituteClock.Now());
        var target = view?.Targets.FirstOrDefault(t => t.TargetId == targetId);
        if (view == null || view.PeriodId != periodId || target == null || target.IsSelf || target.Completed)
            return RedirectToAction(nameof(Index));

        ViewBag.Target = target;
        ViewBag.PeriodId = periodId;
        var criteria = await _voting.GetTargetCriteriaAsync(periodId, targetId, voter.Value.userType, voter.Value.referenceId);
        return View(criteria);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Vote(int periodId, int targetId, Dictionary<int, int> scores)
    {
        var voter = await ResolveVoterAsync();
        if (voter == null) return RedirectToAction(nameof(Index));

        var submission = new BallotSubmission { PeriodId = periodId, TargetId = targetId, Scores = scores ?? new Dictionary<int, int>() };
        var r = await _voting.SubmitAsync(submission, voter.Value.userType, voter.Value.referenceId, InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<(char userType, int referenceId)?> ResolveVoterAsync()
    {
        var userId = _users.GetUserId(User);
        var user = string.IsNullOrEmpty(userId) ? null : await _users.FindByIdAsync(userId);
        if (user == null) return null;
        if (user.UserType == 'e') return ('e', user.ReferenceId);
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
