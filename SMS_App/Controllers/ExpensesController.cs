using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS_App.ViewModels.Accounting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Finance › Expenses: record what the school spends. Each expense posts a payment voucher
/// (debit the type's expense account, credit the cash/bank it was paid from) automatically.
/// </summary>
public class ExpensesController : AccountingControllerBase
{
    public ExpensesController(IAccountingManager accounting, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<ExpensesController> logger)
        : base(accounting, authorization, localizer, logger)
    {
    }

    [HttpGet]
    [Authorize(Policy = "IndexExpensesPolicy")]
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, int? expenseTypeId, string search)
    {
        GlobalUI.PageTitle = "Expenses";
        var model = new ExpenseIndexVM
        {
            From = (from ?? new DateTime(Today.Year, Today.Month, 1)).Date,
            To = (to ?? Today).Date,
            ExpenseTypeId = expenseTypeId,
            Search = search,
            CanCreate = await CanAsync("CreateExpensesPolicy"),
            CanEdit = await CanAsync("EditExpensesPolicy"),
            CanDelete = await CanAsync("DeleteExpensesPolicy")
        };
        model.Expenses = await Accounting.SearchExpensesAsync(new SMS.Entities.Accounting.ExpenseFilter
        {
            From = model.From, To = model.To, ExpenseTypeId = expenseTypeId, Search = search
        });
        var types = await Accounting.GetExpenseTypesAsync();
        model.FilterTypes = new SelectList(types, "Id", "ExpenseTypeName", expenseTypeId);
        if (model.CanCreate)
            model.Form = await WithListsAsync(new ExpenseFormVM { ExpenseDate = Today, PaidFromAccountId = await DefaultCashAsync() });
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CreateExpensesPolicy")]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] ExpenseFormVM form)
    {
        form.Id = 0;
        var result = ModelState.IsValid
            ? await Accounting.SaveExpenseAsync(ToEntity(form), UserName)
            : SMS.Entities.Accounting.AccountingResult.Fail(FirstError());
        if (result.Ok) Success("The expense was saved and posted to the books.");
        else Failure(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = "EditExpensesPolicy")]
    public async Task<IActionResult> Edit(int id)
    {
        var expense = await Accounting.GetExpenseAsync(id);
        if (expense == null) return NotFound();
        GlobalUI.PageTitle = "Edit Expense";
        return View(await WithListsAsync(new ExpenseFormVM
        {
            Id = expense.Id,
            ExpenseDate = expense.ExpenseDate,
            ExpenseTypeId = expense.ExpenseTypeId,
            Amount = expense.Amount,
            PaidFromAccountId = expense.PaidFromAccountId,
            PaidTo = expense.PaidTo,
            Description = expense.Description,
            ReferenceNo = expense.ReferenceNo,
            VoucherId = expense.VoucherId,
            VoucherNo = expense.Voucher?.VoucherNo
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "EditExpensesPolicy")]
    public async Task<IActionResult> Edit(int id, ExpenseFormVM form)
    {
        form.Id = id;
        if (ModelState.IsValid)
        {
            var result = await Accounting.SaveExpenseAsync(ToEntity(form), UserName);
            if (result.Ok)
            {
                Success("The expense was saved and posted to the books.");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
        }
        GlobalUI.PageTitle = "Edit Expense";
        return View(await WithListsAsync(form));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DeleteExpensesPolicy")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Accounting.DeleteExpenseAsync(id, UserName);
        if (result.Ok) Success("The expense was deleted. Its voucher is kept as cancelled.");
        else Failure(result);
        return RedirectToAction(nameof(Index));
    }

    private static Expense ToEntity(ExpenseFormVM form) => new()
    {
        Id = form.Id,
        ExpenseDate = form.ExpenseDate,
        ExpenseTypeId = form.ExpenseTypeId,
        Amount = form.Amount,
        PaidFromAccountId = form.PaidFromAccountId,
        PaidTo = form.PaidTo,
        Description = form.Description,
        ReferenceNo = form.ReferenceNo
    };

    private string FirstError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrEmpty(m))
        ?? "Check the expense details.";

    private async Task<int> DefaultCashAsync() =>
        (await Accounting.GetAccountsAsync()).FirstOrDefault(a => a.SystemKey == "CASH" && a.IsActive)?.Id ?? 0;

    private async Task<ExpenseFormVM> WithListsAsync(ExpenseFormVM form)
    {
        var types = (await Accounting.GetExpenseTypesAsync()).Where(t => t.IsActive || t.Id == form.ExpenseTypeId);
        var cash = (await Accounting.GetAccountsAsync()).Where(a => a.IsCashOrBank && (a.IsActive || a.Id == form.PaidFromAccountId));
        form.ExpenseTypes = new SelectList(types, "Id", "ExpenseTypeName", form.ExpenseTypeId);
        form.PaidFromAccounts = new SelectList(cash, "Id", "Name", form.PaidFromAccountId);
        return form;
    }
}
