using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities.Accounting;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.BLL.Managers.Inventory
{
    public class InventoryManager : IInventoryManager
    {
        private readonly IInventoryRepository _repo;
        private readonly IAccountingManager _accounting;

        public InventoryManager(IInventoryRepository repo, IAccountingManager accounting)
        {
            _repo = repo;
            _accounting = accounting;
        }

        // =====================================================================================
        // Settings
        // =====================================================================================

        public async Task<InventorySetting> GetSettingsAsync() => await _repo.GetSettingsAsync() ?? new InventorySetting();

        public async Task<InventoryResult> SaveSettingsAsync(InventorySetting input, string user)
        {
            if (input == null) return InventoryResult.Fail("The settings are empty.");
            if (input.PostToAccounts)
            {
                var accounts = (await _accounting.GetAccountsAsync()).ToDictionary(a => a.Id);
                if (input.PurchaseAccountId == null || !accounts.TryGetValue(input.PurchaseAccountId.Value, out var purchase)
                    || !purchase.IsActive || purchase.IsCashOrBank)
                    return InventoryResult.Fail("Choose the active account inventory purchases are charged to.");
                if (input.DefaultPaidFromAccountId != null
                    && (!accounts.TryGetValue(input.DefaultPaidFromAccountId.Value, out var cash) || !cash.IsCashOrBank || !cash.IsActive))
                    return InventoryResult.Fail("The usual paid-from account must be an active cash or bank account.");
            }

            var now = DateTime.Now;
            var settings = await _repo.GetSettingsForUpdateAsync();
            if (settings == null)
            {
                settings = new InventorySetting { CreatedBy = user, CreatedAt = now };
                _repo.AddSettings(settings);
            }
            settings.EnablePurchases = input.EnablePurchases;
            settings.EnableIssues = input.EnableIssues;
            settings.EnableDamage = input.EnableDamage;
            settings.DamageRequiresApproval = input.DamageRequiresApproval;
            settings.PostToAccounts = input.PostToAccounts;
            settings.PurchaseAccountId = input.PurchaseAccountId;
            settings.DefaultPaidFromAccountId = input.DefaultPaidFromAccountId;
            settings.EditedBy = user;
            settings.EditedAt = now;
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(settings.Id);
        }

        // =====================================================================================
        // Stores, categories, units
        // =====================================================================================

        public Task<List<InventoryStore>> GetStoresAsync() => _repo.GetStoresAsync();

        public async Task<InventoryResult> SaveStoreAsync(InventoryStore input, string user)
        {
            var name = Clean(input?.Name, 100);
            if (name == null) return InventoryResult.Fail("Enter the store name.");
            if (await _repo.StoreNameExistsAsync(name, input.Id)) return InventoryResult.Fail("Another store already has this name.");
            var location = Clean(input.Location, 200);
            var now = DateTime.Now;

            InventoryStore store;
            if (input.Id == 0)
            {
                store = new InventoryStore { IsActive = true, CreatedBy = user, CreatedAt = now };
                _repo.AddStore(store);
            }
            else
            {
                store = await _repo.GetStoreForUpdateAsync(input.Id);
                if (store == null) return InventoryResult.Fail("The store was not found.");
                if (store.IsActive && !input.IsActive)
                {
                    var stock = (await _repo.GetBalancesAsync()).Where(b => b.StoreId == store.Id).Sum(b => b.Quantity);
                    if (stock != 0) return InventoryResult.Fail("This store still holds stock. Transfer or adjust it to zero before making the store inactive.");
                    var others = (await _repo.GetStoresAsync()).Count(s => s.IsActive && s.Id != store.Id);
                    if (others == 0) return InventoryResult.Fail("Keep at least one active store.");
                }
                store.IsActive = input.IsActive;
            }
            store.Name = name;
            store.Location = location;
            store.EditedBy = user;
            store.EditedAt = now;
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(store.Id);
        }

        public async Task<InventoryResult> DeleteStoreAsync(int id)
        {
            var store = await _repo.GetStoreForUpdateAsync(id);
            if (store == null) return InventoryResult.Fail("The store was not found.");
            if (await _repo.StoreIsUsedAsync(id)) return InventoryResult.Fail("This store has entries, so it cannot be deleted. Mark it inactive instead.");
            if ((await _repo.GetStoresAsync()).Count(s => s.IsActive && s.Id != id) == 0) return InventoryResult.Fail("Keep at least one active store.");
            _repo.RemoveStore(store);
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(id);
        }

        public Task<List<InventoryCategory>> GetCategoriesAsync() => _repo.GetCategoriesAsync();

        public async Task<InventoryResult> SaveCategoryAsync(InventoryCategory input, string user)
        {
            var name = Clean(input?.Name, 100);
            if (name == null) return InventoryResult.Fail("Enter the category name.");
            if (await _repo.CategoryNameExistsAsync(name, input.Id)) return InventoryResult.Fail("Another category already has this name.");
            var now = DateTime.Now;
            InventoryCategory category;
            if (input.Id == 0)
            {
                category = new InventoryCategory { IsActive = true, CreatedBy = user, CreatedAt = now };
                _repo.AddCategory(category);
            }
            else
            {
                category = await _repo.GetCategoryForUpdateAsync(input.Id);
                if (category == null) return InventoryResult.Fail("The category was not found.");
                category.IsActive = input.IsActive;
            }
            category.Name = name;
            category.Description = Clean(input.Description, 300);
            category.EditedBy = user;
            category.EditedAt = now;
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(category.Id);
        }

        public async Task<InventoryResult> DeleteCategoryAsync(int id)
        {
            var category = await _repo.GetCategoryForUpdateAsync(id);
            if (category == null) return InventoryResult.Fail("The category was not found.");
            if (await _repo.CategoryIsUsedAsync(id)) return InventoryResult.Fail("Items belong to this category, so it cannot be deleted. Mark it inactive instead.");
            _repo.RemoveCategory(category);
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(id);
        }

        public Task<List<InventoryUnit>> GetUnitsAsync() => _repo.GetUnitsAsync();

        public async Task<InventoryResult> SaveUnitAsync(InventoryUnit input, string user)
        {
            var name = Clean(input?.Name, 30);
            if (name == null) return InventoryResult.Fail("Enter the unit name.");
            if (await _repo.UnitNameExistsAsync(name, input.Id)) return InventoryResult.Fail("Another unit already has this name.");
            var now = DateTime.Now;
            InventoryUnit unit;
            if (input.Id == 0)
            {
                unit = new InventoryUnit { IsActive = true, CreatedBy = user, CreatedAt = now };
                _repo.AddUnit(unit);
            }
            else
            {
                unit = await _repo.GetUnitForUpdateAsync(input.Id);
                if (unit == null) return InventoryResult.Fail("The unit was not found.");
                unit.IsActive = input.IsActive;
            }
            unit.Name = name;
            unit.EditedBy = user;
            unit.EditedAt = now;
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(unit.Id);
        }

        public async Task<InventoryResult> DeleteUnitAsync(int id)
        {
            var unit = await _repo.GetUnitForUpdateAsync(id);
            if (unit == null) return InventoryResult.Fail("The unit was not found.");
            if (await _repo.UnitIsUsedAsync(id)) return InventoryResult.Fail("Items use this unit, so it cannot be deleted. Mark it inactive instead.");
            _repo.RemoveUnit(unit);
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(id);
        }

        // =====================================================================================
        // Items
        // =====================================================================================

        public Task<List<InventoryItem>> GetItemsAsync() => _repo.GetItemsAsync();

        public Task<InventoryItem> GetItemAsync(int id) => _repo.GetItemAsync(id);

        public async Task<InventoryResult> SaveItemAsync(InventoryItem input, string user)
        {
            if (input == null) return InventoryResult.Fail("The item is empty.");
            var name = Clean(input.Name, 150);
            if (name == null) return InventoryResult.Fail("Enter the item name.");
            var code = Clean(input.Code, 30);
            if (code == null && input.Id == 0) code = $"ITM-{await _repo.GetMaxItemIdAsync() + 1:0000}";
            if (code == null) return InventoryResult.Fail("Enter the item code.");
            if (await _repo.ItemCodeExistsAsync(code, input.Id)) return InventoryResult.Fail("Another item already uses this code.");
            if (input.ReorderLevel < 0) return InventoryResult.Fail("The re-order level cannot be negative.");
            if (input.ReorderLevel > InventoryRules.MaxValue) return InventoryResult.Fail("The re-order level is too large.");

            var category = (await _repo.GetCategoriesAsync()).FirstOrDefault(c => c.Id == input.CategoryId);
            if (category == null) return InventoryResult.Fail("Choose the category.");
            var unit = (await _repo.GetUnitsAsync()).FirstOrDefault(u => u.Id == input.UnitId);
            if (unit == null) return InventoryResult.Fail("Choose the unit.");

            var now = DateTime.Now;
            InventoryItem item;
            if (input.Id == 0)
            {
                if (!category.IsActive) return InventoryResult.Fail("This category is inactive.");
                if (!unit.IsActive) return InventoryResult.Fail("This unit is inactive.");
                item = new InventoryItem { IsActive = true, CreatedBy = user, CreatedAt = now };
                _repo.AddItem(item);
            }
            else
            {
                item = await _repo.GetItemForUpdateAsync(input.Id);
                if (item == null) return InventoryResult.Fail("The item was not found.");
                if (item.UnitId != unit.Id && await _repo.ItemIsUsedAsync(item.Id))
                    return InventoryResult.Fail("This item already has stock entries, so its unit cannot be changed.");
                item.IsActive = input.IsActive;
            }
            item.Code = code;
            item.Name = name;
            item.CategoryId = category.Id;
            item.UnitId = unit.Id;
            item.ReorderLevel = InventoryRules.Qty(input.ReorderLevel);
            item.Description = Clean(input.Description, 300);
            item.EditedBy = user;
            item.EditedAt = now;
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(item.Id);
        }

        public async Task<InventoryResult> DeleteItemAsync(int id)
        {
            var item = await _repo.GetItemForUpdateAsync(id);
            if (item == null) return InventoryResult.Fail("The item was not found.");
            if (await _repo.ItemIsUsedAsync(id)) return InventoryResult.Fail("This item has stock entries, so it cannot be deleted. Mark it inactive instead.");
            _repo.RemoveItem(item);
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(id);
        }

        // =====================================================================================
        // Suppliers
        // =====================================================================================

        public async Task<List<InventorySupplierRow>> GetSupplierRowsAsync()
        {
            var suppliers = await _repo.GetSuppliersAsync();
            var totals = await _repo.GetSupplierTotalsAsync();
            return suppliers.Select(s => ToRow(s, totals)).ToList();
        }

        public async Task<InventorySupplierRow> GetSupplierRowAsync(int id)
        {
            var supplier = (await _repo.GetSuppliersAsync()).FirstOrDefault(s => s.Id == id);
            return supplier == null ? null : ToRow(supplier, await _repo.GetSupplierTotalsAsync(id));
        }

        private static InventorySupplierRow ToRow(InventorySupplier s, Dictionary<int, (decimal Purchased, decimal PaidAtPurchase, decimal Payments)> totals)
        {
            totals.TryGetValue(s.Id, out var t);
            return new InventorySupplierRow
            {
                Supplier = s,
                Purchased = t.Purchased,
                Paid = t.PaidAtPurchase + t.Payments,
                Due = InventoryRules.SupplierDue(s.OpeningDue, t.Purchased, t.PaidAtPurchase, t.Payments)
            };
        }

        public async Task<InventoryResult> SaveSupplierAsync(InventorySupplier input, string user)
        {
            var name = Clean(input?.Name, 150);
            if (name == null) return InventoryResult.Fail("Enter the supplier name.");
            if (await _repo.SupplierNameExistsAsync(name, input.Id)) return InventoryResult.Fail("Another supplier already has this name.");
            var openingDue = InventoryRules.Money(input.OpeningDue);
            if (openingDue < 0) return InventoryResult.Fail("The opening due cannot be negative.");
            if (openingDue > InventoryRules.MaxValue) return InventoryResult.Fail("The opening due is too large.");

            var now = DateTime.Now;
            InventorySupplier supplier;
            if (input.Id == 0)
            {
                supplier = new InventorySupplier { IsActive = true, CreatedBy = user, CreatedAt = now };
                _repo.AddSupplier(supplier);
            }
            else
            {
                supplier = await _repo.GetSupplierForUpdateAsync(input.Id);
                if (supplier == null) return InventoryResult.Fail("The supplier was not found.");
                supplier.IsActive = input.IsActive;
            }
            supplier.Name = name;
            supplier.ContactPerson = Clean(input.ContactPerson, 100);
            supplier.Phone = Clean(input.Phone, 30);
            supplier.Email = Clean(input.Email, 100);
            supplier.Address = Clean(input.Address, 300);
            supplier.OpeningDue = openingDue;
            supplier.EditedBy = user;
            supplier.EditedAt = now;
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(supplier.Id);
        }

        public async Task<InventoryResult> DeleteSupplierAsync(int id)
        {
            var supplier = await _repo.GetSupplierForUpdateAsync(id);
            if (supplier == null) return InventoryResult.Fail("The supplier was not found.");
            if (await _repo.SupplierIsUsedAsync(id)) return InventoryResult.Fail("This supplier has purchases or payments, so it cannot be deleted. Mark it inactive instead.");
            if (supplier.OpeningDue != 0) return InventoryResult.Fail("This supplier has an opening due. Set it to zero before deleting the supplier.");
            _repo.RemoveSupplier(supplier);
            await _repo.SaveChangesAsync();
            return InventoryResult.Success(id);
        }

        // =====================================================================================
        // Documents
        // =====================================================================================

        public Task<List<InventoryDocumentListItem>> SearchDocumentsAsync(InventoryDocumentFilter filter) =>
            _repo.SearchDocumentsAsync(filter ?? new InventoryDocumentFilter());

        public Task<InventoryDocument> GetDocumentAsync(int id) => _repo.GetDocumentAsync(id);

        public Task<int> CountPendingDamageAsync() => _repo.CountPendingDamageAsync();

        public Task<Dictionary<int, string>> GetEmployeeNamesAsync(bool all = false) => _repo.GetEmployeeNamesAsync(all);

        public async Task<InventoryResult> CreateDocumentAsync(InventoryDocumentInput input, string user, DateTime today)
        {
            if (input == null) return InventoryResult.Fail("The entry is empty.");
            if (!Enum.IsDefined(typeof(InventoryDocType), input.DocType)) return InventoryResult.Fail("Unknown entry type.");
            if (input.DocDate == default) return InventoryResult.Fail("Enter the date.");
            if (input.DocDate.Date > today.Date) return InventoryResult.Fail("The date cannot be in the future.");

            var settings = await GetSettingsAsync();
            var type = input.DocType;
            if ((type == InventoryDocType.Purchase || type == InventoryDocType.SupplierPayment) && !settings.EnablePurchases)
                return InventoryResult.Fail("Suppliers & purchases are switched off in the inventory settings.");
            if (type == InventoryDocType.Issue && !settings.EnableIssues)
                return InventoryResult.Fail("Issuing to employees is switched off in the inventory settings.");
            if (type == InventoryDocType.Damage && !settings.EnableDamage)
                return InventoryResult.Fail("Damage & wastage is switched off in the inventory settings.");

            var stores = (await _repo.GetStoresAsync()).ToDictionary(s => s.Id);
            var doc = new InventoryDocument
            {
                DocType = type,
                DocDate = input.DocDate.Date,
                Status = InventoryDocStatus.Posted,
                Reference = Clean(input.Reference, 100),
                Remarks = Clean(input.Remarks, 500)
            };

            List<InventoryLineInput> lines = new();
            if (InventoryRules.HasStockLines(type))
            {
                if (input.StoreId == null || !stores.TryGetValue(input.StoreId.Value, out var store) || !store.IsActive)
                    return InventoryResult.Fail("Choose the store.");
                doc.StoreId = store.Id;

                var (validLines, lineError) = InventoryRules.ValidateLines(type, input.Lines);
                if (lineError != null) return InventoryResult.Fail(lineError);
                lines = validLines;
                var items = (await _repo.GetItemsAsync()).ToDictionary(i => i.Id);
                foreach (var l in lines)
                {
                    if (!items.TryGetValue(l.ItemId, out var item)) return InventoryResult.Fail("An item on the list was not found.");
                    if (!item.IsActive && (type == InventoryDocType.Purchase || (type == InventoryDocType.Adjustment && l.Quantity > 0)))
                        return InventoryResult.Fail("{0} is inactive, so it cannot be bought or added.", item.Name);
                }
            }

            switch (type)
            {
                case InventoryDocType.Purchase:
                {
                    doc.TotalAmount = InventoryRules.Money(lines.Sum(l => InventoryRules.Money(l.Quantity * l.UnitPrice)));
                    var paid = InventoryRules.Money(input.PaidAmount);
                    if (paid < 0) return InventoryResult.Fail("The amount paid cannot be negative.");
                    if (paid > doc.TotalAmount) return InventoryResult.Fail("The amount paid is more than the purchase total.");
                    doc.PaidAmount = paid;
                    if (input.SupplierId != null)
                    {
                        var supplier = (await _repo.GetSuppliersAsync()).FirstOrDefault(s => s.Id == input.SupplierId.Value);
                        if (supplier == null || !supplier.IsActive) return InventoryResult.Fail("Choose an active supplier.");
                        doc.SupplierId = supplier.Id;
                    }
                    else if (paid < doc.TotalAmount)
                    {
                        return InventoryResult.Fail("Choose the supplier: part of this purchase is unpaid, so it is owed to them.");
                    }
                    var payError = await CheckPaidFromAsync(settings, paid, input.PaidFromAccountId);
                    if (payError != null) return InventoryResult.Fail(payError);
                    doc.PaidFromAccountId = paid > 0 ? input.PaidFromAccountId : null;
                    break;
                }
                case InventoryDocType.SupplierPayment:
                {
                    var supplier = input.SupplierId == null ? null : await GetSupplierRowAsync(input.SupplierId.Value);
                    if (supplier == null) return InventoryResult.Fail("Choose the supplier.");
                    var amount = InventoryRules.Money(input.PaidAmount);
                    if (amount <= 0) return InventoryResult.Fail("Enter an amount greater than zero.");
                    if (amount > supplier.Due) return InventoryResult.Fail("The amount is more than what is owed to this supplier.");
                    var payError = await CheckPaidFromAsync(settings, amount, input.PaidFromAccountId);
                    if (payError != null) return InventoryResult.Fail(payError);
                    doc.SupplierId = supplier.Supplier.Id;
                    doc.TotalAmount = amount;
                    doc.PaidAmount = amount;
                    doc.PaidFromAccountId = input.PaidFromAccountId;
                    break;
                }
                case InventoryDocType.Issue:
                {
                    if (input.EmployeeId == null || await _repo.GetActiveEmployeeNameAsync(input.EmployeeId.Value) == null)
                        return InventoryResult.Fail("Choose the active employee who receives the items.");
                    doc.EmployeeId = input.EmployeeId;
                    break;
                }
                case InventoryDocType.Transfer:
                {
                    if (input.ToStoreId == null || !stores.TryGetValue(input.ToStoreId.Value, out var to) || !to.IsActive)
                        return InventoryResult.Fail("Choose the store the items go to.");
                    if (to.Id == doc.StoreId) return InventoryResult.Fail("Choose two different stores.");
                    doc.ToStoreId = to.Id;
                    break;
                }
                case InventoryDocType.Damage:
                    if (settings.DamageRequiresApproval) doc.Status = InventoryDocStatus.Pending;
                    break;
            }

            foreach (var l in lines)
            {
                doc.Lines.Add(new InventoryDocumentLine
                {
                    ItemId = l.ItemId,
                    Quantity = l.Quantity,
                    UnitPrice = l.UnitPrice,
                    Amount = InventoryRules.Money(l.Quantity * l.UnitPrice),
                    DamageReason = l.DamageReason,
                    Note = l.Note
                });
            }

            var result = await _repo.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.Now;
                if (doc.Status == InventoryDocStatus.Posted && InventoryRules.HasStockLines(type))
                {
                    var (movements, stockError) = await BuildMovementsAsync(doc, user, now);
                    if (stockError != null) return stockError;
                    _repo.AddMovements(movements);
                }
                else if (doc.Status == InventoryDocStatus.Pending)
                {
                    // Not deducted yet, but refuse a write-off of stock the store does not have.
                    var stockError = await CheckAvailableAsync(doc);
                    if (stockError != null) return stockError;
                }

                var prefix = InventoryRules.NumberPrefix(type, doc.DocDate);
                doc.DocNo = InventoryRules.NextNumber(prefix, await _repo.GetLastDocNoAsync(prefix));
                doc.CreatedBy = user;
                doc.CreatedAt = now;
                doc.EditedBy = user;
                doc.EditedAt = now;
                foreach (var a in input.Attachments ?? new List<InventoryAttachmentInput>())
                {
                    doc.Attachments.Add(new InventoryAttachment
                    {
                        StoredName = a.StoredName,
                        FileName = InventoryRules.Trim(a.FileName, 200),
                        Size = a.Size,
                        UploadedBy = user,
                        UploadedAt = now
                    });
                }
                doc.History.Add(new InventoryDocumentHistory
                {
                    Action = doc.Status == InventoryDocStatus.Pending ? "Submitted for approval" : "Recorded",
                    By = user,
                    At = now
                });
                _repo.AddDocument(doc);
                await _repo.SaveChangesAsync();
                return InventoryResult.Success(doc.Id);
            }, r => r.Ok);

            if (!result.Ok) return result;
            var warning = await PostPaymentAsync(settings, doc, user);
            return InventoryResult.Success(result.Id, warning);
        }

        public async Task<InventoryResult> ApproveDamageAsync(int id, string note, string user)
        {
            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var doc = await _repo.GetDocumentForUpdateAsync(id);
                if (doc == null) return InventoryResult.Fail("The entry was not found.");
                if (!InventoryRules.CanDecide(doc.DocType, doc.Status)) return InventoryResult.Fail("Only a pending damage entry can be approved.");

                var now = DateTime.Now;
                var (movements, stockError) = await BuildMovementsAsync(doc, user, now);
                if (stockError != null)
                    return InventoryResult.Fail("Not enough {0} in the store: {1} {2} on hand, {3} needed. Reduce the quantity or reject the entry.", stockError.ErrorArgs);
                _repo.AddMovements(movements);

                doc.Status = InventoryDocStatus.Posted;
                doc.DecidedBy = user;
                doc.DecidedAt = now;
                doc.DecisionNote = Clean(note, 300);
                doc.EditedBy = user;
                doc.EditedAt = now;
                _repo.AddHistory(new InventoryDocumentHistory { DocumentId = doc.Id, Action = "Approved", Note = doc.DecisionNote, By = user, At = now });
                await _repo.SaveChangesAsync();
                return InventoryResult.Success(doc.Id);
            }, r => r.Ok);
        }

        public async Task<InventoryResult> RejectDamageAsync(int id, string note, string user)
        {
            var reason = Clean(note, 300);
            if (reason == null) return InventoryResult.Fail("Write why the entry is rejected.");
            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var doc = await _repo.GetDocumentForUpdateAsync(id);
                if (doc == null) return InventoryResult.Fail("The entry was not found.");
                if (!InventoryRules.CanDecide(doc.DocType, doc.Status)) return InventoryResult.Fail("Only a pending damage entry can be rejected.");
                var now = DateTime.Now;
                doc.Status = InventoryDocStatus.Rejected;
                doc.DecidedBy = user;
                doc.DecidedAt = now;
                doc.DecisionNote = reason;
                doc.EditedBy = user;
                doc.EditedAt = now;
                _repo.AddHistory(new InventoryDocumentHistory { DocumentId = doc.Id, Action = "Rejected", Note = reason, By = user, At = now });
                await _repo.SaveChangesAsync();
                return InventoryResult.Success(doc.Id);
            }, r => r.Ok);
        }

        public async Task<InventoryResult> CancelDocumentAsync(int id, string reason, string user)
        {
            var why = Clean(reason, 300);
            if (why == null) return InventoryResult.Fail("Write why the entry is cancelled.");

            InventoryDocType docType = default;
            var result = await _repo.ExecuteInTransactionAsync(async () =>
            {
                var doc = await _repo.GetDocumentForUpdateAsync(id);
                if (doc == null) return InventoryResult.Fail("The entry was not found.");
                if (!InventoryRules.CanCancel(doc.Status)) return InventoryResult.Fail("This entry is already cancelled or rejected.");
                docType = doc.DocType;
                var now = DateTime.Now;

                if (doc.Status == InventoryDocStatus.Posted && InventoryRules.HasStockLines(doc.DocType))
                {
                    var (reversals, stockError) = await BuildReversalsAsync(doc, user, now);
                    if (stockError != null) return stockError;
                    _repo.AddMovements(reversals);
                }

                doc.Status = InventoryDocStatus.Cancelled;
                doc.CancelledBy = user;
                doc.CancelledAt = now;
                doc.CancelReason = why;
                doc.EditedBy = user;
                doc.EditedAt = now;
                _repo.AddHistory(new InventoryDocumentHistory { DocumentId = doc.Id, Action = "Cancelled", Note = why, By = user, At = now });
                await _repo.SaveChangesAsync();
                return InventoryResult.Success(doc.Id);
            }, r => r.Ok);

            if (!result.Ok) return result;
            var source = VoucherSourceFor(docType);
            if (source == null) return result;
            try
            {
                var cancel = await _accounting.CancelSourceVoucherAsync(source.Value, id, "The inventory entry was cancelled: " + why, user);
                return cancel.Ok ? result : InventoryResult.Success(id, VoucherNotCancelled);
            }
            catch (Exception)
            {
                return InventoryResult.Success(id, VoucherNotCancelled);
            }
        }

        // =====================================================================================
        // Stock and reports
        // =====================================================================================

        public async Task<List<InventoryStockRow>> GetStockAsync(int? storeId = null, int? categoryId = null, bool lowOnly = false)
        {
            var items = await _repo.GetItemsAsync();
            var balances = await _repo.GetBalancesAsync();
            var stores = (await _repo.GetStoresAsync()).ToDictionary(s => s.Id, s => s.Name);

            IEnumerable<InventoryStockRow> rows;
            if (storeId.HasValue)
            {
                var inStore = balances.Where(b => b.StoreId == storeId.Value).ToDictionary(b => b.ItemId);
                // Within one store, value it at the item's average cost across all stores.
                var itemTotals = balances.GroupBy(b => b.ItemId).ToDictionary(g => g.Key, g => (Qty: g.Sum(b => b.Quantity), Value: g.Sum(b => b.Value)));
                rows = items
                    .Where(i => i.IsActive || inStore.ContainsKey(i.Id))
                    .Select(i =>
                    {
                        var qty = inStore.TryGetValue(i.Id, out var b) ? b.Quantity : 0;
                        itemTotals.TryGetValue(i.Id, out var t);
                        var value = t.Qty > 0 ? InventoryRules.OutgoingValue(qty, t.Qty, t.Value) : 0;
                        return Row(i, storeId, stores.GetValueOrDefault(storeId.Value), qty, value);
                    });
            }
            else
            {
                var totals = balances.GroupBy(b => b.ItemId).ToDictionary(g => g.Key, g => (Qty: g.Sum(b => b.Quantity), Value: g.Sum(b => b.Value)));
                rows = items
                    .Where(i => i.IsActive || (totals.TryGetValue(i.Id, out var t) && t.Qty != 0))
                    .Select(i =>
                    {
                        totals.TryGetValue(i.Id, out var t);
                        return Row(i, null, null, t.Qty, t.Value);
                    });
            }

            if (categoryId.HasValue) rows = rows.Where(r => items.First(i => i.Id == r.ItemId).CategoryId == categoryId.Value);
            if (lowOnly) rows = rows.Where(r => r.IsLow);
            return rows.OrderBy(r => r.CategoryName).ThenBy(r => r.ItemName).ToList();
        }

        private static InventoryStockRow Row(InventoryItem i, int? storeId, string storeName, decimal qty, decimal value) => new()
        {
            ItemId = i.Id,
            ItemCode = i.Code,
            ItemName = i.Name,
            CategoryName = i.Category?.Name,
            UnitName = i.Unit?.Name,
            StoreId = storeId,
            StoreName = storeName,
            Quantity = qty,
            Value = value,
            ReorderLevel = i.ReorderLevel,
            ItemIsActive = i.IsActive
        };

        public async Task<Dictionary<int, decimal>> GetStoreQuantitiesAsync() =>
            (await _repo.GetBalancesAsync()).GroupBy(b => b.StoreId).ToDictionary(g => g.Key, g => g.Sum(b => b.Quantity));

        public async Task<Dictionary<int, Dictionary<int, decimal>>> GetAvailableAsync() =>
            (await _repo.GetBalancesAsync())
                .GroupBy(b => b.StoreId)
                .ToDictionary(g => g.Key, g => g.Where(b => b.Quantity != 0).ToDictionary(b => b.ItemId, b => b.Quantity));

        public async Task<InventoryLedgerReport> GetLedgerAsync(int itemId, int? storeId, DateTime from, DateTime to)
        {
            var item = await _repo.GetItemAsync(itemId);
            if (item == null) return null;
            if (to < from) (from, to) = (to, from);
            var report = new InventoryLedgerReport
            {
                Item = item,
                From = from.Date,
                To = to.Date,
                OpeningQuantity = await _repo.GetQuantityBeforeAsync(itemId, storeId, from.Date)
            };
            var running = report.OpeningQuantity;
            foreach (var row in await _repo.GetLedgerRowsAsync(itemId, storeId, from, to))
            {
                running += row.In - row.Out;
                row.Balance = running;
                report.Rows.Add(row);
            }
            report.ClosingQuantity = running;
            return report;
        }

        public Task<List<InventoryDamageReportRow>> GetDamageReportAsync(DateTime from, DateTime to, int? storeId) =>
            _repo.GetDamageRowsAsync(from, to, storeId);

        public Task<List<InventoryIssueReportRow>> GetIssueReportAsync(DateTime from, DateTime to, int? employeeId) =>
            _repo.GetIssueRowsAsync(from, to, employeeId);

        // =====================================================================================
        // Helpers
        // =====================================================================================

        /// <summary>
        /// The stock movements a posted document writes. Stock leaving a store is valued at the item's
        /// moving average cost and may not take the store below zero.
        /// </summary>
        private async Task<(List<InventoryMovement> Movements, InventoryResult Error)> BuildMovementsAsync(InventoryDocument doc, string user, DateTime now)
        {
            var itemIds = doc.Lines.Select(l => l.ItemId).ToList();
            var balances = await _repo.GetBalancesAsync(itemIds);
            var items = (await _repo.GetItemsAsync()).ToDictionary(i => i.Id);
            var storeQty = balances.ToDictionary(b => (b.ItemId, b.StoreId), b => b.Quantity);
            var itemQty = balances.GroupBy(b => b.ItemId).ToDictionary(g => g.Key, g => g.Sum(b => b.Quantity));
            var itemValue = balances.GroupBy(b => b.ItemId).ToDictionary(g => g.Key, g => g.Sum(b => b.Value));
            var storeId = doc.StoreId!.Value;

            var movements = new List<InventoryMovement>();
            InventoryMovement Move(int itemId, int store, decimal qty, decimal value) => new()
            {
                Document = doc.Id == 0 ? doc : null,
                DocumentId = doc.Id,
                ItemId = itemId,
                StoreId = store,
                MovementDate = doc.DocDate,
                Quantity = qty,
                Value = value,
                CreatedBy = user,
                CreatedAt = now
            };

            foreach (var line in doc.Lines)
            {
                var onHandStore = storeQty.GetValueOrDefault((line.ItemId, storeId));
                var onHandQty = itemQty.GetValueOrDefault(line.ItemId);
                var onHandValue = itemValue.GetValueOrDefault(line.ItemId);
                var name = items.TryGetValue(line.ItemId, out var item) ? item.Name : "An item";
                var unit = item?.Unit?.Name;

                var incoming = doc.DocType == InventoryDocType.Purchase
                               || (doc.DocType == InventoryDocType.Adjustment && line.Quantity > 0);
                if (incoming)
                {
                    // Bought / added stock is valued at its price; an adjustment without a price takes the current average.
                    var value = line.UnitPrice > 0 || doc.DocType == InventoryDocType.Purchase
                        ? InventoryRules.Money(line.Quantity * line.UnitPrice)
                        : InventoryRules.Money(line.Quantity * InventoryRules.AverageCost(onHandQty, onHandValue));
                    movements.Add(Move(line.ItemId, storeId, line.Quantity, value));
                    continue;
                }

                var qty = Math.Abs(line.Quantity);
                if (qty > onHandStore)
                    return (null, InventoryResult.Fail("Not enough {0} in the store: {1} {2} on hand, {3} needed.", name, Fmt(onHandStore), unit, Fmt(qty)));
                var outValue = InventoryRules.OutgoingValue(qty, onHandQty, onHandValue);
                movements.Add(Move(line.ItemId, storeId, -qty, -outValue));
                if (doc.DocType == InventoryDocType.Transfer)
                    movements.Add(Move(line.ItemId, doc.ToStoreId!.Value, qty, outValue));
            }
            return (movements, null);
        }

        /// <summary>A pending damage entry must not ask for more than the store holds now.</summary>
        private async Task<InventoryResult> CheckAvailableAsync(InventoryDocument doc)
        {
            var balances = await _repo.GetBalancesAsync(doc.Lines.Select(l => l.ItemId));
            var items = (await _repo.GetItemsAsync()).ToDictionary(i => i.Id);
            foreach (var line in doc.Lines)
            {
                var onHand = balances.Where(b => b.ItemId == line.ItemId && b.StoreId == doc.StoreId).Sum(b => b.Quantity);
                if (line.Quantity > onHand)
                {
                    var item = items.GetValueOrDefault(line.ItemId);
                    return InventoryResult.Fail("Not enough {0} in the store: {1} {2} on hand, {3} written off.", item?.Name, Fmt(onHand), item?.Unit?.Name, Fmt(line.Quantity));
                }
            }
            return null;
        }

        /// <summary>
        /// Movements that undo a posted document. Stock that came in is taken back out at the current
        /// average cost (and only if the store still has it); stock that went out comes back at the value
        /// it left with. Transfers mirror exactly.
        /// </summary>
        private async Task<(List<InventoryMovement> Movements, InventoryResult Error)> BuildReversalsAsync(InventoryDocument doc, string user, DateTime now)
        {
            var original = (await _repo.GetDocumentMovementsAsync(doc.Id)).Where(m => !m.IsReversal).ToList();
            var balances = await _repo.GetBalancesAsync(original.Select(m => m.ItemId));
            var items = (await _repo.GetItemsAsync()).ToDictionary(i => i.Id);
            var stores = (await _repo.GetStoresAsync()).ToDictionary(s => s.Id, s => s.Name);
            var storeQty = balances.ToDictionary(b => (b.ItemId, b.StoreId), b => b.Quantity);
            var itemQty = balances.GroupBy(b => b.ItemId).ToDictionary(g => g.Key, g => g.Sum(b => b.Quantity));
            var itemValue = balances.GroupBy(b => b.ItemId).ToDictionary(g => g.Key, g => g.Sum(b => b.Value));

            var reversals = new List<InventoryMovement>();
            foreach (var m in original)
            {
                decimal value;
                if (m.Quantity > 0)
                {
                    var inStore = storeQty.GetValueOrDefault((m.ItemId, m.StoreId));
                    if (m.Quantity > inStore)
                    {
                        var item = items.GetValueOrDefault(m.ItemId);
                        return (null, InventoryResult.Fail(
                            "{0} from this entry has already been used: {1} holds {2} {3}, {4} would be taken back. Cancel the later issues first, or record a stock adjustment instead.",
                            item?.Name, stores.GetValueOrDefault(m.StoreId), Fmt(inStore), item?.Unit?.Name, Fmt(m.Quantity)));
                    }
                    value = doc.DocType == InventoryDocType.Transfer
                        ? m.Value
                        : InventoryRules.OutgoingValue(m.Quantity, itemQty.GetValueOrDefault(m.ItemId), itemValue.GetValueOrDefault(m.ItemId));
                    storeQty[(m.ItemId, m.StoreId)] = inStore - m.Quantity;
                    itemQty[m.ItemId] = itemQty.GetValueOrDefault(m.ItemId) - m.Quantity;
                    itemValue[m.ItemId] = itemValue.GetValueOrDefault(m.ItemId) - value;
                }
                else
                {
                    value = -m.Value;
                }
                reversals.Add(new InventoryMovement
                {
                    DocumentId = doc.Id,
                    ItemId = m.ItemId,
                    StoreId = m.StoreId,
                    MovementDate = m.MovementDate,
                    Quantity = -m.Quantity,
                    Value = m.Quantity > 0 ? -value : value,
                    IsReversal = true,
                    CreatedBy = user,
                    CreatedAt = now
                });
            }
            return (reversals, null);
        }

        private async Task<string> CheckPaidFromAsync(InventorySetting settings, decimal amount, int? paidFromAccountId)
        {
            if (amount <= 0) return null;
            if (paidFromAccountId == null)
                return settings.PostToAccounts ? "Choose the cash or bank account the money was paid from." : null;
            var account = (await _accounting.GetAccountsAsync()).FirstOrDefault(a => a.Id == paidFromAccountId.Value);
            return account == null || !account.IsCashOrBank || !account.IsActive
                ? "Choose the active cash or bank account the money was paid from."
                : null;
        }

        /// <summary>Best-effort posting of money paid to Accounts. Returns a warning, never throws.</summary>
        private async Task<string> PostPaymentAsync(InventorySetting settings, InventoryDocument doc, string user)
        {
            var source = VoucherSourceFor(doc.DocType);
            if (source == null || !settings.PostToAccounts || doc.PaidAmount <= 0 || doc.PaidFromAccountId == null) return null;
            if (settings.PurchaseAccountId == null) return "Saved, but not posted to Accounts: choose the purchases account in the inventory settings.";

            var supplierName = doc.SupplierId == null ? null : (await _repo.GetSuppliersAsync()).FirstOrDefault(s => s.Id == doc.SupplierId)?.Name;
            var narration = doc.DocType == InventoryDocType.Purchase
                ? $"Inventory purchase {doc.DocNo}" + (supplierName != null ? $" from {supplierName}" : "")
                : $"Payment to supplier {supplierName} ({doc.DocNo})";
            try
            {
                var posted = await _accounting.PostSourcePaymentAsync(source.Value, doc.Id, doc.DocDate, doc.PaidAmount,
                    settings.PurchaseAccountId.Value, doc.PaidFromAccountId.Value, narration, doc.Reference ?? doc.DocNo, user);
                return posted.Ok ? null : NotPosted;
            }
            catch (Exception)
            {
                return NotPosted;
            }
        }

        private const string NotPosted = "Saved, but not posted to Accounts. Check the inventory settings and Finance › Vouchers.";
        private const string VoucherNotCancelled = "The entry was cancelled, but its voucher could not be cancelled. Cancel it in Finance › Vouchers.";

        private static VoucherSource? VoucherSourceFor(InventoryDocType type) => type switch
        {
            InventoryDocType.Purchase => VoucherSource.InventoryPurchase,
            InventoryDocType.SupplierPayment => VoucherSource.InventorySupplierPayment,
            _ => null
        };

        private static string Clean(string value, int max) =>
            string.IsNullOrWhiteSpace(value) ? null : InventoryRules.Trim(value.Trim(), max);

        private static string Fmt(decimal qty) => qty.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }
}
