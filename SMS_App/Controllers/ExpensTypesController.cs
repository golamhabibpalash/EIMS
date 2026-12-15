using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS.Entities.Accounting;
using SMS_App.ViewModels.Accounting;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Finance › Expenses › Expense Types. Each type is booked to an expense account; leave the account
/// empty and one of the same name is created. (Keeps the historical "ExpensTypes" route and policy names.)
/// </summary>
public class ExpensTypesController : AccountingControllerBase
{
    public ExpensTypesController(IAccountingManager accounting, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<ExpensTypesController> logger)
        : base(accounting, authorization, localizer, logger)
    {
    }

    [HttpGet]
    [Authorize(Policy = "IndexExpensTypesPolicy")]
    public async Task<IActionResult> Index(int? edit)
    {
        GlobalUI.PageTitle = "Expense Types";
        var model = await BuildAsync(new ExpenseTypeFormVM());
        if (edit.HasValue && model.CanEdit)
        {
            var type = model.ExpenseTypes.FirstOrDefault(t => t.Id == edit.Value);
            if (type != null)
            {
                model.Form = new ExpenseTypeFormVM
                {
                    Id = type.Id,
                    ExpenseTypeName = type.ExpenseTypeName,
                    Description = type.Description,
                    AccountHeadId = type.AccountHeadId,
                    IsActive = type.IsActive
                };
                model.ExpenseAccounts = await ExpenseAccountsAsync(type.AccountHeadId);
            }
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CreateExpensTypesPolicy")]
    public Task<IActionResult> Create([Bind(Prefix = "Form")] ExpenseTypeFormVM form)
    {
        form.Id = 0;
        form.IsActive = true;
        return SaveAsync(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "EditExpensTypesPolicy")]
    public Task<IActionResult> Edit([Bind(Prefix = "Form")] ExpenseTypeFormVM form) => SaveAsync(form);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DeleteExpensTypesPolicy")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Accounting.DeleteExpenseTypeAsync(id);
        if (result.Ok) Success("The expense type was deleted.");
        else Failure(result);
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SaveAsync(ExpenseTypeFormVM form)
    {
        if (ModelState.IsValid)
        {
            var result = await Accounting.SaveExpenseTypeAsync(new ExpenseType
            {
                Id = form.Id,
                ExpenseTypeName = form.ExpenseTypeName,
                Description = form.Description,
                AccountHeadId = form.AccountHeadId,
                IsActive = form.IsActive
            }, UserName);
            if (result.Ok)
            {
                Success("The expense type was saved.");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
        }
        GlobalUI.PageTitle = "Expense Types";
        return View(nameof(Index), await BuildAsync(form));
    }

    private async Task<ExpenseTypeIndexVM> BuildAsync(ExpenseTypeFormVM form) => new()
    {
        ExpenseTypes = await Accounting.GetExpenseTypesAsync(),
        Form = form,
        ExpenseAccounts = await ExpenseAccountsAsync(form.AccountHeadId),
        CanCreate = await CanAsync("CreateExpensTypesPolicy"),
        CanEdit = await CanAsync("EditExpensTypesPolicy"),
        CanDelete = await CanAsync("DeleteExpensTypesPolicy")
    };

    private async Task<SelectList> ExpenseAccountsAsync(int selected) =>
        new((await Accounting.GetAccountsAsync())
                .Where(a => a.AccountType == AccountType.Expense && (a.IsActive || a.Id == selected))
                .Select(a => new { a.Id, Text = $"{a.Code} - {a.Name}" }),
            "Id", "Text", selected);
}
