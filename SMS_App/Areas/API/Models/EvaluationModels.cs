using System.Collections.Generic;

namespace SMS_App.Areas.API.Models;

// Mobile JSON contract for the Teacher/Employee Evaluation voting slice. These shapes are the
// wire contract the SchoolBD Flutter app consumes; they project the BLL voter views
// (VoterPeriodView / VoterCriterionView) and never carry any score of any target — the voting
// endpoints are read/submit only, exactly like the manager they sit on. Serialized camelCase.

/// <summary>The single currently-open period a voter can act on, with per-target completed flags.</summary>
public class EvaluationCurrentDto
{
    public bool HasActivePeriod { get; set; }
    public EvaluationPeriodDto Period { get; set; }

    /// <summary>Members this voter may actually evaluate (self excluded).</summary>
    public int TotalTargets { get; set; }
    public int Completed { get; set; }
    public int Pending { get; set; }

    public List<EvaluationTargetDto> Targets { get; set; } = new();
}

public class EvaluationPeriodDto
{
    public int Id { get; set; }
    public string Title { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }

    /// <summary>English month name for a header fallback; the app localises its own labels.</summary>
    public string MonthName { get; set; }

    /// <summary>ISO-8601 (no offset) institute wall-clock times; the app parses with DateTime.parse.</summary>
    public string VotingOpensAt { get; set; }
    public string VotingClosesAt { get; set; }

    public bool IsOpenNow { get; set; }
}

public class EvaluationTargetDto
{
    public int TargetId { get; set; }

    /// <summary>"teacher" or "employee".</summary>
    public string TargetType { get; set; }

    public string Name { get; set; }
    public string Designation { get; set; }

    /// <summary>Instance-relative photo path (resolve against the instance base URL), or null.</summary>
    public string PhotoUrl { get; set; }

    public bool Completed { get; set; }

    /// <summary>The signed-in user's own target row — never votable.</summary>
    public bool IsSelf { get; set; }
}

public class EvaluationCriteriaDto
{
    public int PeriodId { get; set; }
    public int TargetId { get; set; }
    public List<EvaluationCriterionDto> Criteria { get; set; } = new();
}

public class EvaluationCriterionDto
{
    /// <summary>The period's frozen criterion id — what a submitted score references.</summary>
    public int Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public int MinScore { get; set; }
    public int MaxScore { get; set; }
    public bool IsRequired { get; set; }
}

/// <summary>POST body: one score per criterion for one target in one period.</summary>
public class BallotSubmitRequest
{
    public int PeriodId { get; set; }
    public int TargetId { get; set; }
    public List<BallotScoreDto> Scores { get; set; } = new();
}

public class BallotScoreDto
{
    /// <summary>The period criterion id (EvaluationCriterionDto.Id).</summary>
    public int CriterionId { get; set; }
    public int Score { get; set; }
}

/// <summary>
/// Submit outcome. Business failures (already voted, window closed, not eligible, self, invalid
/// scores) return HTTP 200 with Succeeded=false and a user-safe Message, plus the refreshed counts
/// so the app can reconcile without revealing any score.
/// </summary>
public class BallotSubmitResultDto
{
    public bool Succeeded { get; set; }
    public string Message { get; set; }
    public int TotalTargets { get; set; }
    public int Completed { get; set; }
    public int Pending { get; set; }
}
