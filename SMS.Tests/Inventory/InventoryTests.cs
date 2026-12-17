using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SMS.BLL.Managers.Accounting;
using SMS.BLL.Managers.Inventory;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Accounting;
using SMS.Entities.Inventory;
using Xunit;

namespace SMS.Tests.Inventory
{
    /// <summary>Inventory: stock in/out, average cost, damage approval, cancellation, supplier dues, posting to Accounts.</summary>
    public class InventoryTests
    {
        private const string User = "tester", Approver = "approver";
        private const int Main = 1, Lab = 2, Pens = 1, Paper = 2, Old = 3, Supplier = 1, Teacher = 7;
        private const int Cash = 1, Stationery = 2;
        private static readonly DateTime Today = new(2026, 12, 17);

        private readonly ApplicationDbContext _db;
        private readonly InventoryManager _manager;

        public InventoryTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);

            _db.AccountHeads.AddRange(
                new AccountHead { Id = Cash, Code = "1001", Name = "Cash in Hand", AccountType = AccountType.Asset, IsCashOrBank = true, IsActive = true, SystemKey = "CASH" },
                new AccountHead { Id = Stationery, Code = "5004", Name = "Stationery & Printing", AccountType = AccountType.Expense, IsActive = true });
            _db.AccountingSettings.Add(new AccountingSetting { Id = 1, StartDate = new DateTime(2026, 1, 1), FeeCashAccountId = Cash });
            _db.InventorySettings.Add(new InventorySetting { Id = 1, PurchaseAccountId = Stationery, DefaultPaidFromAccountId = Cash });
            _db.InventoryStores.AddRange(new InventoryStore { Id = Main, Name = "Main Store" }, new InventoryStore { Id = Lab, Name = "Lab Store" });
            _db.InventoryCategories.Add(new InventoryCategory { Id = 1, Name = "Stationery" });
            _db.InventoryUnits.Add(new InventoryUnit { Id = 1, Name = "pcs" });
            _db.InventoryItems.AddRange(
                new InventoryItem { Id = Pens, Code = "P1", Name = "Pen", CategoryId = 1, UnitId = 1, ReorderLevel = 5 },
                new InventoryItem { Id = Paper, Code = "P2", Name = "Paper", CategoryId = 1, UnitId = 1 },
                new InventoryItem { Id = Old, Code = "P3", Name = "Old item", CategoryId = 1, UnitId = 1, IsActive = false });
            _db.InventorySuppliers.Add(new InventorySupplier { Id = Supplier, Name = "Book House", OpeningDue = 100 });
            _db.Employee.Add(new Employee { Id = Teacher, EmployeeName = "Rahima", EmployeeNameBangla = "Rahima", Status = true });
            _db.SaveChanges();
            _db.ChangeTracker.Clear();

            _manager = new InventoryManager(new InventoryRepository(_db), new AccountingManager(new AccountingRepository(_db)));
        }

        private static InventoryDocumentInput Doc(InventoryDocType type, params (int Item, decimal Qty, decimal Price)[] lines) => new()
        {
            DocType = type,
            DocDate = Today,
            StoreId = Main,
            Lines = lines.Select(l => new InventoryLineInput
            {
                ItemId = l.Item, Quantity = l.Qty, UnitPrice = l.Price,
                DamageReason = type == InventoryDocType.Damage ? InventoryDamageReason.Broken : null
            }).ToList()
        };

        private async Task<int> BuyAsync(decimal qty, decimal price, decimal paid = 0, int item = Pens)
        {
            var input = Doc(InventoryDocType.Purchase, (item, qty, price));
            input.SupplierId = Supplier;
            input.PaidAmount = paid;
            input.PaidFromAccountId = paid > 0 ? Cash : null;
            var result = await _manager.CreateDocumentAsync(input, User, Today);
            Assert.True(result.Ok, result.Error);
            return result.Id;
        }

        private async Task<InventoryStockRow> StockAsync(int item = Pens, int? store = null) =>
            (await _manager.GetStockAsync(store)).Single(r => r.ItemId == item);

        // ---- Rules ---------------------------------------------------------------------

        [Fact]
        public void Numbers_run_per_type_and_year()
        {
            Assert.Equal("PUR-2026-", InventoryRules.NumberPrefix(InventoryDocType.Purchase, Today));
            Assert.Equal("DMG-2026-00001", InventoryRules.NextNumber("DMG-2026-", null));
            Assert.Equal("DMG-2026-00013", InventoryRules.NextNumber("DMG-2026-", "DMG-2026-00012"));
        }

        [Fact]
        public void Lines_must_be_complete_and_not_repeat_an_item()
        {
            Assert.NotNull(InventoryRules.ValidateLines(InventoryDocType.Issue, new InventoryLineInput[0]).Error);
            Assert.NotNull(InventoryRules.ValidateLines(InventoryDocType.Issue, new[] { new InventoryLineInput { ItemId = 1, Quantity = 0 } }).Error);
            Assert.NotNull(InventoryRules.ValidateLines(InventoryDocType.Issue, new[] { new InventoryLineInput { ItemId = 1, Quantity = 1 }, new InventoryLineInput { ItemId = 1, Quantity = 2 } }).Error);
            Assert.NotNull(InventoryRules.ValidateLines(InventoryDocType.Damage, new[] { new InventoryLineInput { ItemId = 1, Quantity = 1 } }).Error);
            Assert.Null(InventoryRules.ValidateLines(InventoryDocType.Adjustment, new[] { new InventoryLineInput { ItemId = 1, Quantity = -2 } }).Error);
        }

        [Fact]
        public void Taking_the_last_stock_takes_all_of_its_value()
        {
            Assert.Equal(33.33m, InventoryRules.OutgoingValue(1, 3, 100));
            Assert.Equal(100m, InventoryRules.OutgoingValue(3, 3, 100));
            Assert.Equal(50m, InventoryRules.SupplierDue(100, 200, 50, 200));
        }

        // ---- Stock in / out --------------------------------------------------------------

        [Fact]
        public async Task Purchases_add_stock_and_issues_take_it_out_at_average_cost()
        {
            await BuyAsync(10, 10);   // 100
            await BuyAsync(10, 20);   // 200 → average 15
            var issue = Doc(InventoryDocType.Issue, (Pens, 4, 0));
            issue.EmployeeId = Teacher;
            var result = await _manager.CreateDocumentAsync(issue, User, Today);
            Assert.True(result.Ok, result.Error);

            var stock = await StockAsync();
            Assert.Equal(16, stock.Quantity);
            Assert.Equal(240, stock.Value);
            Assert.Equal(15, stock.AverageCost);
        }

        [Fact]
        public async Task Stock_can_never_go_below_zero()
        {
            await BuyAsync(3, 10);
            var issue = Doc(InventoryDocType.Issue, (Pens, 4, 0));
            issue.EmployeeId = Teacher;

            var result = await _manager.CreateDocumentAsync(issue, User, Today);

            Assert.False(result.Ok);
            Assert.Contains("Not enough Pen", string.Format(result.Error, result.ErrorArgs));
            Assert.Equal(3, (await StockAsync()).Quantity);
        }

        [Fact]
        public async Task A_transfer_moves_stock_between_stores_without_changing_its_value()
        {
            await BuyAsync(10, 10);
            var transfer = Doc(InventoryDocType.Transfer, (Pens, 4, 0));
            transfer.ToStoreId = Lab;
            Assert.True((await _manager.CreateDocumentAsync(transfer, User, Today)).Ok);

            Assert.Equal(6, (await StockAsync(store: Main)).Quantity);
            Assert.Equal(4, (await StockAsync(store: Lab)).Quantity);
            Assert.Equal(100, (await StockAsync()).Value);
        }

        [Fact]
        public async Task Future_dates_inactive_items_and_switched_off_features_are_refused()
        {
            var future = Doc(InventoryDocType.Adjustment, (Pens, 1, 1));
            future.DocDate = Today.AddDays(1);
            Assert.False((await _manager.CreateDocumentAsync(future, User, Today)).Ok);

            Assert.False((await _manager.CreateDocumentAsync(Doc(InventoryDocType.Adjustment, (Old, 1, 1)), User, Today)).Ok);

            var settings = await _manager.GetSettingsAsync();
            settings.EnableIssues = false;
            Assert.True((await _manager.SaveSettingsAsync(settings, User)).Ok);
            var issue = Doc(InventoryDocType.Issue, (Pens, 1, 0));
            issue.EmployeeId = Teacher;
            Assert.Contains("switched off", (await _manager.CreateDocumentAsync(issue, User, Today)).Error);
        }

        // ---- Damage & wastage ------------------------------------------------------------

        [Fact]
        public async Task Damage_waits_for_approval_and_only_then_deducts_stock()
        {
            await BuyAsync(10, 10);
            var damage = await _manager.CreateDocumentAsync(Doc(InventoryDocType.Damage, (Pens, 2, 0)), User, Today);
            Assert.True(damage.Ok, damage.Error);
            Assert.Equal(InventoryDocStatus.Pending, (await _manager.GetDocumentAsync(damage.Id)).Status);
            Assert.Equal(10, (await StockAsync()).Quantity);

            var approved = await _manager.ApproveDamageAsync(damage.Id, "Checked", Approver);
            Assert.True(approved.Ok, approved.Error);

            var doc = await _manager.GetDocumentAsync(damage.Id);
            Assert.Equal(InventoryDocStatus.Posted, doc.Status);
            Assert.Equal(Approver, doc.DecidedBy);
            Assert.Equal(new[] { "Submitted for approval", "Approved" }, doc.History.OrderBy(h => h.Id).Select(h => h.Action));
            Assert.Equal(8, (await StockAsync()).Quantity);
            var report = await _manager.GetDamageReportAsync(Today, Today, null);
            Assert.Equal(20, Assert.Single(report).Value);
        }

        [Fact]
        public async Task A_rejected_damage_entry_never_touches_stock_and_needs_a_reason()
        {
            await BuyAsync(10, 10);
            var damage = await _manager.CreateDocumentAsync(Doc(InventoryDocType.Damage, (Pens, 2, 0)), User, Today);

            Assert.False((await _manager.RejectDamageAsync(damage.Id, " ", Approver)).Ok);
            Assert.True((await _manager.RejectDamageAsync(damage.Id, "Not damaged", Approver)).Ok);
            Assert.False((await _manager.ApproveDamageAsync(damage.Id, null, Approver)).Ok);
            Assert.Equal(10, (await StockAsync()).Quantity);
        }

        [Fact]
        public async Task Without_approval_damage_is_deducted_at_once()
        {
            var settings = await _manager.GetSettingsAsync();
            settings.DamageRequiresApproval = false;
            await _manager.SaveSettingsAsync(settings, User);
            await BuyAsync(10, 10);

            var damage = await _manager.CreateDocumentAsync(Doc(InventoryDocType.Damage, (Pens, 3, 0)), User, Today);

            Assert.Equal(InventoryDocStatus.Posted, (await _manager.GetDocumentAsync(damage.Id)).Status);
            Assert.Equal(7, (await StockAsync()).Quantity);
        }

        // ---- Cancelling ------------------------------------------------------------------

        [Fact]
        public async Task Cancelling_an_issue_puts_the_stock_back_and_keeps_the_history()
        {
            await BuyAsync(10, 10);
            var issue = Doc(InventoryDocType.Issue, (Pens, 4, 0));
            issue.EmployeeId = Teacher;
            var issued = await _manager.CreateDocumentAsync(issue, User, Today);

            Assert.False((await _manager.CancelDocumentAsync(issued.Id, "", User)).Ok);
            Assert.True((await _manager.CancelDocumentAsync(issued.Id, "Wrong teacher", User)).Ok);

            Assert.Equal(10, (await StockAsync()).Quantity);
            Assert.Equal(100, (await StockAsync()).Value);
            Assert.Equal(3, _db.InventoryMovements.Count()); // purchase, issue, and the issue's reversal
            Assert.False((await _manager.CancelDocumentAsync(issued.Id, "Again", User)).Ok);
        }

        [Fact]
        public async Task A_purchase_whose_stock_was_used_cannot_be_cancelled()
        {
            var bought = await BuyAsync(5, 10);
            var issue = Doc(InventoryDocType.Issue, (Pens, 2, 0));
            issue.EmployeeId = Teacher;
            await _manager.CreateDocumentAsync(issue, User, Today);

            var result = await _manager.CancelDocumentAsync(bought, "Mistake", User);

            Assert.False(result.Ok);
            Assert.Contains("already been used", result.Error);
            Assert.Equal("Pen", result.ErrorArgs[0]);
        }

        // ---- Suppliers and Accounts ------------------------------------------------------

        [Fact]
        public async Task Unpaid_purchases_are_owed_to_the_supplier_until_paid()
        {
            await BuyAsync(10, 50, paid: 200);   // 500, 300 unpaid
            var row = await _manager.GetSupplierRowAsync(Supplier);
            Assert.Equal(400, row.Due);          // + opening due 100

            var tooMuch = new InventoryDocumentInput { DocType = InventoryDocType.SupplierPayment, DocDate = Today, SupplierId = Supplier, PaidAmount = 401, PaidFromAccountId = Cash };
            Assert.False((await _manager.CreateDocumentAsync(tooMuch, User, Today)).Ok);

            tooMuch.PaidAmount = 150;
            Assert.True((await _manager.CreateDocumentAsync(tooMuch, User, Today)).Ok);
            Assert.Equal(250, (await _manager.GetSupplierRowAsync(Supplier)).Due);
        }

        [Fact]
        public async Task A_credit_purchase_needs_a_supplier()
        {
            var input = Doc(InventoryDocType.Purchase, (Pens, 2, 10));
            input.PaidAmount = 5;
            input.PaidFromAccountId = Cash;

            Assert.Contains("supplier", (await _manager.CreateDocumentAsync(input, User, Today)).Error);
        }

        [Fact]
        public async Task Money_paid_is_posted_to_accounts_and_cancelled_with_the_entry()
        {
            var bought = await BuyAsync(10, 50, paid: 200);

            var voucher = _db.Vouchers.Include(v => v.Lines).Single(v => v.Source == VoucherSource.InventoryPurchase && v.SourceId == bought);
            Assert.Equal(200, voucher.Amount);
            Assert.Equal(200, voucher.Lines.Single(l => l.AccountHeadId == Stationery).Debit);
            Assert.Equal(200, voucher.Lines.Single(l => l.AccountHeadId == Cash).Credit);

            Assert.True((await _manager.CancelDocumentAsync(bought, "Returned", User)).Ok);
            Assert.True(_db.Vouchers.Single(v => v.Id == voucher.Id).IsCancelled);
        }

        [Fact]
        public async Task Nothing_is_posted_when_posting_is_switched_off()
        {
            var settings = await _manager.GetSettingsAsync();
            settings.PostToAccounts = false;
            await _manager.SaveSettingsAsync(settings, User);

            await BuyAsync(10, 50, paid: 200);

            Assert.Empty(_db.Vouchers);
        }

        // ---- Ledger ----------------------------------------------------------------------

        [Fact]
        public async Task The_item_ledger_shows_every_movement_with_a_running_balance()
        {
            await BuyAsync(10, 10);
            var issue = Doc(InventoryDocType.Issue, (Pens, 4, 0));
            issue.EmployeeId = Teacher;
            await _manager.CreateDocumentAsync(issue, User, Today);

            var ledger = await _manager.GetLedgerAsync(Pens, null, Today, Today);

            Assert.Equal(0, ledger.OpeningQuantity);
            Assert.Equal(new[] { 10m, 6m }, ledger.Rows.Select(r => r.Balance));
            Assert.Equal("Rahima", ledger.Rows[1].Party);
            Assert.Equal(6, ledger.ClosingQuantity);
        }
    }
}
