# Teacher / Employee Evaluation Module

Anonymous, configurable evaluation of teachers and other employees by students, teachers and
employees. Students, teachers and employees cast ballots; teachers and employees are evaluated. A
person cannot evaluate themselves, votes one ballot per target per period, and scores 1..10 per
criterion. Individual votes are confidential. Authority configures templates/periods, calculates,
approves and publishes rankings.

This document is the implementation reference. It is grounded in the actual EIMS codebase, not an
idealised design — read it with `EIMS/CLAUDE.md` (the module follows EIMS's 6-layer chain, claim
auth, per-provider idempotent SQL scripts, and JWT mobile API conventions).

## 1. How it fits EIMS

- **Identity.** EIMS has no generic "person": a login is `ApplicationUser` with `UserType`
  (`'e'` employee / `'s'` student) + `ReferenceId` (→ `Employee.Id` / `Student.Id`). A **voter** is
  `(UserType, ReferenceId)`; a **target** is always an `Employee`.
- **Teacher vs employee** is decided by the Identity *Teacher* role (looked up via `UserManager`,
  a presentation concern), passed into the period manager when snapshots are built.
- **Attendance** reuses the existing punch model only: `Tran_MachineRawPunch` (a punch = present
  that day) minus the `OffDay` holiday calendar. EIMS stores no leave/half-day/late data, so those
  are intentionally not modelled (documented assumption below).
- **Scheduling** is manual/on-demand: Hangfire is force-disabled under multi-tenancy, so there are
  no background jobs. Every operation is idempotent and tenant-aware, ready to wire to jobs later.
- **Schema** ships as hand-run idempotent per-provider scripts (EIMS can't scaffold EF migrations).

## 2. Architecture (6 layers, downward only)

```
SMS_App (Controllers/Views/API)        -> authority + voter web UI, public board, mobile API
  SMS.BLL/Managers/Evaluation          -> Template/Period/Voting/Result/Publication managers
    + Scoring/ (pure engines)          -> EvaluationScoringEngine, AttendanceScoreCalculator,
                                          CombinedScoreCalculator, YearlyAggregator, PeriodRules
  SMS.DAL/.../Evaluation               -> 6 repositories
    SMS.DB/ApplicationDbContext        -> DbSets + ConfigureEvaluation
      SMS.Entities/Evaluation          -> 19 entities + enums + read/view models
```

Pure logic (scoring, aggregation, rules) is isolated from EF/I-O so it is unit-tested directly.

## 3. Database (ER)

19 tables, all prefixed `Evaluation`. Arrows are FKs (all `ON DELETE RESTRICT`).

```
EvaluationTemplate 1─* EvaluationTemplateVersion 1─* EvaluationCriterion
                              │ (snapshot source)
AcademicSession *─1 EvaluationPeriod ─┐
EvaluationTemplate(Version) *─1 ──────┤
                                      ├─* EvaluationPeriodCriterion   (frozen criteria snapshot)
                                      ├─* EvaluationGroupWeight        (voter-group weights)
                                      ├─* EvaluationEligibleVoter      (frozen WHO-may-vote)
                                      └─* EvaluationTarget             (frozen WHO-is-evaluated; →Employee)

EvaluationBallotLedger  (period,target,VoterType,VoterReferenceId)  -- knows the voter; UNIQUE one-vote
EvaluationBallot        (period,target,VoterGroup)                  -- anonymous; NO voter ref
  └─* EvaluationBallotScore (→ EvaluationPeriodCriterion, Score)
          ↑ ledger and ballot are NEVER joined (no shared key)

EvaluationAttendanceSnapshot   (period,target; present/working/%/score)
EvaluationAuthorityAssessment  (period,target; management score)
EvaluationMonthlyResult 1─* EvaluationMonthlyCriterionScore
EvaluationYearlyResult
EvaluationPublication 1─* EvaluationPublicationItem   (immutable published snapshot)
EvaluationAuditLog
```

### Anonymity model (the core guarantee)

Choice implemented: **separated ledger + anonymous ballot, no stored link** (`UX_EvaluationBallotLedger_OneVote`).

- The **ledger** records *that* a voter voted a target (to enforce one-vote and drive the
  completed/pending UI) and holds **no scores**.
- The **ballot** holds the scores and a coarse `VoterGroup` bucket (needed for group weighting) and
  **no voter reference, no ledger FK, no shared token**.
- Both are written in one atomic `SubmitBallotAsync` and are **never joined** by application code.
- Ballot/score/ledger entities deliberately do **not** inherit `CommonProps` (its `CreatedBy` would
  leak the voter).
- **Residual risk (documented, as the spec allows):** a party with raw database access could try to
  correlate a ledger row and a ballot row by their submission timestamps. The app never does, and
  timestamps are stored at second resolution. Stronger (cryptographic) unlinkability was offered and
  not chosen. Audit logs never record voter+score together.

### Historical integrity (snapshots)

A period freezes its own `EvaluationPeriodCriterion`, `EvaluationGroupWeight`, `EvaluationEligibleVoter`
and `EvaluationTarget` rows. Ballots score the **frozen** criteria, not live template criteria.
Editing a template (new version), or a student/employee going inactive later, never alters a past
period. Publications freeze their ranked items; corrections are new publications, never edits.

## 4. Scoring rules (all decimal, 4 dp, away-from-zero)

- **Criterion average** = mean of the integer scores actually given; an unscored criterion is
  excluded, **never treated as zero**.
- **Weighted scoring** combines criteria by weight, **renormalised over the criteria that were
  scored** (a missing criterion lowers nobody to zero). Weights must total 100% (validated).
- **Equal scoring** = mean of criterion averages.
- **Voter-group weighting** computes each present group's score, then blends groups by configured
  weight, **renormalised over groups that actually voted**. Group weights must total 100%.
- **Participation**: below `MinParticipationThreshold` valid ballots → flagged `MeetsParticipationThreshold=false`,
  excluded from ranking, sensitive criterion detail withheld.
- **Attendance score** = present/working → % → 0..10 (guards /0).
- **Combined score** = weighted blend of voting/attendance/management (0..10 each), renormalised over
  present components; **never overwrites the raw `VotingScore`** (separate column).
- **Yearly** = simple or vote-weighted mean of qualifying months; below-threshold months excluded
  (counted, never zeroed).
- **Ranking** within target type with tie-break policy (shared rank / more valid votes / lower id).

## 5. Period lifecycle (state machine)

`Draft → Scheduled → Open → Closed → Processing → Calculated → Approved → Published`, plus
`Cancelled` (terminal) and backward edges for recalculation/unapproval/unpublish. Transitions are
validated server-side in `EvaluationPeriodRules.CanTransition`; config is editable only in
Draft/Scheduled. Opening re-freezes eligibility + targets at that moment. All multi-row writes run in
a serializable transaction.

## 6. Permission matrix

Voting needs **no claim** — any authenticated student/employee in a period's frozen eligible list may
vote. Authority screens/APIs use claims (seeded under Administration > Evaluation, granted to every
SuperAdmin by `Evaluation_Claims_*.sql`):

| Capability | Policy | Claim |
|---|---|---|
| View dashboard / overview | `ViewEvaluationPolicy` | `View Evaluation` |
| Manage templates + criteria/versions | `ManageEvaluationTemplatesPolicy` | `Manage Evaluation Templates` |
| Manage periods + eligibility + open/close | `ManageEvaluationPeriodsPolicy` | `Manage Evaluation Periods` |
| Calculate results | `CalculateEvaluationResultsPolicy` | `Calculate Evaluation Results` |
| Approve results | `ApproveEvaluationResultsPolicy` | `Approve Evaluation Results` |
| Publish / unpublish | `PublishEvaluationResultsPolicy` | `Publish Evaluation Results` |
| View analytics | `ViewEvaluationAnalyticsPolicy` | `View Evaluation Analytics` |

## 7. Mobile API (JWT bearer) — implemented

`Areas/API/Controllers/EvaluationController.cs` (DTOs in `Areas/API/Models/EvaluationModels.cs`):

- `GET  /API/Evaluation/current` — current open period for the signed-in voter, per-target
  completed/self flags, completed/pending counts. `HasActivePeriod=false` when none/ineligible.
- `GET  /API/Evaluation/criteria?periodId=&targetId=` — criteria to score (shape only, no scores),
  filtered to those applying to this voter + target type.
- `POST /API/Evaluation/ballots` — cast one anonymous ballot. Business failures return HTTP 200 with
  `Succeeded=false` + a safe message + refreshed counts; never reveals a score.

All rules stay in `IEvaluationVotingManager`; the controller only resolves the bearer account to a
voter and shapes JSON. No endpoint returns any target's score.

Published results for the app are served by `Areas/API/Controllers/EvaluationResultsController.cs`
(DTOs in `Areas/API/Models/EvaluationResultsModels.cs`), `[AllowAnonymous]` like `InstituteController`:

- `GET /API/EvaluationResults/publications` — published, `Public`-audience publications past go-live.
- `GET /API/EvaluationResults/publications/{id}` — one such publication with its frozen ranked items
  (scores only when `ShowScores`).

It returns **only** published Public snapshots — never a ballot, voter, or unpublished/limited result.

## 8. Deployment / migration

**Automatic (single-tenant instances).** The schema now **self-applies on startup**:
`SchemaBootstrapper` (wired in `Program.cs`) runs these scripts — embedded in `SMS_App.dll`, picked
per `DatabaseProvider` — on every boot, idempotently. So a normal deploy (app restart) brings each
instance's own database up to date with no manual SQL. The two scripts, in order:

1. `Resources/sql/Evaluation_{SqlServer,PostgreSQL}.sql` — the 19 tables + indexes.
2. `Resources/sql/Evaluation_Claims_{SqlServer,PostgreSQL}.sql` — the 7 permissions + SuperAdmin
   grant **and** the standalone `MyEvaluation` voter menu module/submodule. (SQL Server sessions need
   `QUOTED_IDENTIFIER ON`; the app's connections have it, `sqlcmd` needs `-I`.)

You can still run them by hand (they're idempotent) — e.g. for the multi-tenant platform, where
schema is applied per school by the `platform` CLI, not at startup.

Users must log out/in (or wait ~15 min) for new permissions to apply. On a brand-new database the EF
model (`ConfigureEvaluation`) creates the same schema via `EnsureCreated`; the scripts are for
existing databases. Keep the scripts and the EF model in step (regenerate DDL with
`Database.GenerateCreateScript()` per `CLAUDE.md`).

`Resources/sql/Seed_AllMenus_SuperAdmin_PostgreSQL.sql` is regenerated to include the new menu +
permissions (`SuperAdminMenuScriptTests`).

## 9. Assumptions / open questions

- **Weekly off days**: `GetWorkingDaysAsync` subtracts only `OffDay` holiday ranges. EIMS stores no
  separate weekly-off calendar, so a weekly holiday (e.g. Friday) is excluded **only if** entered as
  an `OffDay`. Confirm whether weekly offs should be derived another way.
- **Attendance metrics** are present/absent/% only (no late/leave/half-day — not in EIMS data).
- **Scheduling** is manual (no Hangfire under multi-tenancy); auto open/close/publish are future work.

## 10. Status / outstanding

Done: domain + DbContext + SQL scripts (phases 1–3), repositories (4), managers + pure engines
(5), DI/policies/nav (6), authority web UI — dashboard, templates/criteria/versions, periods +
eligibility + lifecycle, results (monthly/yearly/assessments), approve/publish (7), voter web UI —
`MyEvaluations` (8), public publication board at `/results` — `EvaluationBoardController` (9), mobile
voting + published-results APIs (10), tests (11), this doc (12).

Outstanding: automatic open/close/publish scheduling (no Hangfire under multi-tenancy — manual for
now), and the weekly-off / richer attendance questions in §9.

## 11. New / changed files

New: `SMS.Entities/Evaluation/`, `SMS.DAL/.../Evaluation/`, `SMS.BLL/Managers/Evaluation/` (+
`Scoring/`), `SMS.BLL/Contracts/Evaluation/`, `Resources/sql/Evaluation*`, `SMS.Tests/Evaluation/`,
`SMS_App/Areas/API/{Controllers,Models}/Evaluation*`, the web controllers (`EvaluationController`,
`EvaluationTemplatesController`, `EvaluationPeriodsController`, `EvaluationResultsController`,
`EvaluationPublicationsController`, `EvaluationBoardController`, `MyEvaluationsController`), their
`SMS_App/Views/Evaluation*` + `Views/MyEvaluations/`, `SMS_App/ViewModels/Evaluation/`, and this doc.
Changed: `SMS.DB/ApplicationDbContext.cs` (DbSets + `ConfigureEvaluation`), `SMS_App/Configurations/
DependencyInjectionConfiguration.cs`, `AuthorizationPolicies.cs`, `SMS_App/SiteMap.Config`,
`SMS_App/Utilities/ViewComponents/NavigationViewComponent.cs` (the `EvaluationVoterAccess` virtual
menu claim), `SMS_App/Resources/SharedResource.bn.resx`,
`Resources/sql/Seed_AllMenus_SuperAdmin_PostgreSQL.sql`.
