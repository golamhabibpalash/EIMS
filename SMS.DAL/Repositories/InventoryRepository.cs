using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public class InventoryRepository : Repository<InventoryItem>, IInventoryRepository
    {
        public InventoryRepository(ApplicationDbContext context) : base(context)
        {
        }

        // ---- Settings ------------------------------------------------------------------

        public Task<InventorySetting> GetSettingsAsync() =>
            _context.InventorySettings.OrderBy(s => s.Id).FirstOrDefaultAsync();

        public Task<InventorySetting> GetSettingsForUpdateAsync() =>
            _context.InventorySettings.AsTracking().OrderBy(s => s.Id).FirstOrDefaultAsync();

        public void AddSettings(InventorySetting settings) => _context.InventorySettings.Add(settings);

        // ---- Stores --------------------------------------------------------------------

        public Task<List<InventoryStore>> GetStoresAsync() =>
            _context.InventoryStores.OrderBy(s => s.Name).ToListAsync();

        public Task<InventoryStore> GetStoreForUpdateAsync(int id) =>
            _context.InventoryStores.AsTracking().FirstOrDefaultAsync(s => s.Id == id);

        public Task<bool> StoreNameExistsAsync(string name, int exceptId)
        {
            var n = name.Trim().ToLower();
            return _context.InventoryStores.AnyAsync(s => s.Name.ToLower() == n && s.Id != exceptId);
        }

        public async Task<bool> StoreIsUsedAsync(int id) =>
            await _context.InventoryMovements.AnyAsync(m => m.StoreId == id)
            || await _context.InventoryDocuments.AnyAsync(d => d.StoreId == id || d.ToStoreId == id);

        public void AddStore(InventoryStore store) => _context.InventoryStores.Add(store);

        public void RemoveStore(InventoryStore store) => _context.InventoryStores.Remove(store);

        // ---- Categories ----------------------------------------------------------------

        public Task<List<InventoryCategory>> GetCategoriesAsync() =>
            _context.InventoryCategories.OrderBy(c => c.Name).ToListAsync();

        public Task<InventoryCategory> GetCategoryForUpdateAsync(int id) =>
            _context.InventoryCategories.AsTracking().FirstOrDefaultAsync(c => c.Id == id);

        public Task<bool> CategoryNameExistsAsync(string name, int exceptId)
        {
            var n = name.Trim().ToLower();
            return _context.InventoryCategories.AnyAsync(c => c.Name.ToLower() == n && c.Id != exceptId);
        }

        public Task<bool> CategoryIsUsedAsync(int id) => _context.InventoryItems.AnyAsync(i => i.CategoryId == id);

        public void AddCategory(InventoryCategory category) => _context.InventoryCategories.Add(category);

        public void RemoveCategory(InventoryCategory category) => _context.InventoryCategories.Remove(category);

        // ---- Units ---------------------------------------------------------------------

        public Task<List<InventoryUnit>> GetUnitsAsync() =>
            _context.InventoryUnits.OrderBy(u => u.Name).ToListAsync();

        public Task<InventoryUnit> GetUnitForUpdateAsync(int id) =>
            _context.InventoryUnits.AsTracking().FirstOrDefaultAsync(u => u.Id == id);

        public Task<bool> UnitNameExistsAsync(string name, int exceptId)
        {
            var n = name.Trim().ToLower();
            return _context.InventoryUnits.AnyAsync(u => u.Name.ToLower() == n && u.Id != exceptId);
        }

        public Task<bool> UnitIsUsedAsync(int id) => _context.InventoryItems.AnyAsync(i => i.UnitId == id);

        public void AddUnit(InventoryUnit unit) => _context.InventoryUnits.Add(unit);

        public void RemoveUnit(InventoryUnit unit) => _context.InventoryUnits.Remove(unit);

        // ---- Items ---------------------------------------------------------------------

        public Task<List<InventoryItem>> GetItemsAsync() =>
            _context.InventoryItems.Include(i => i.Category).Include(i => i.Unit)
                .OrderBy(i => i.Name).ToListAsync();

        public Task<InventoryItem> GetItemAsync(int id) =>
            _context.InventoryItems.Include(i => i.Category).Include(i => i.Unit).FirstOrDefaultAsync(i => i.Id == id);

        public Task<InventoryItem> GetItemForUpdateAsync(int id) =>
            _context.InventoryItems.AsTracking().FirstOrDefaultAsync(i => i.Id == id);

        public Task<bool> ItemCodeExistsAsync(string code, int exceptId)
        {
            var c = code.Trim().ToLower();
            return _context.InventoryItems.AnyAsync(i => i.Code.ToLower() == c && i.Id != exceptId);
        }

        public async Task<bool> ItemIsUsedAsync(int id) =>
            await _context.InventoryDocumentLines.AnyAsync(l => l.ItemId == id)
            || await _context.InventoryMovements.AnyAsync(m => m.ItemId == id);

        public async Task<int> GetMaxItemIdAsync() =>
            await _context.InventoryItems.Select(i => (int?)i.Id).MaxAsync() ?? 0;

        public void AddItem(InventoryItem item) => _context.InventoryItems.Add(item);

        public void RemoveItem(InventoryItem item) => _context.InventoryItems.Remove(item);

        // ---- Suppliers -----------------------------------------------------------------

        public Task<List<InventorySupplier>> GetSuppliersAsync() =>
            _context.InventorySuppliers.OrderBy(s => s.Name).ToListAsync();

        public Task<InventorySupplier> GetSupplierForUpdateAsync(int id) =>
            _context.InventorySuppliers.AsTracking().FirstOrDefaultAsync(s => s.Id == id);

        public Task<bool> SupplierNameExistsAsync(string name, int exceptId)
        {
            var n = name.Trim().ToLower();
            return _context.InventorySuppliers.AnyAsync(s => s.Name.ToLower() == n && s.Id != exceptId);
        }

        public Task<bool> SupplierIsUsedAsync(int id) => _context.InventoryDocuments.AnyAsync(d => d.SupplierId == id);

        public void AddSupplier(InventorySupplier supplier) => _context.InventorySuppliers.Add(supplier);

        public void RemoveSupplier(InventorySupplier supplier) => _context.InventorySuppliers.Remove(supplier);

        public async Task<Dictionary<int, (decimal Purchased, decimal PaidAtPurchase, decimal Payments)>> GetSupplierTotalsAsync(int? supplierId = null)
        {
            var query = _context.InventoryDocuments.Where(d => d.SupplierId != null && d.Status != InventoryDocStatus.Cancelled
                && (d.DocType == InventoryDocType.Purchase || d.DocType == InventoryDocType.SupplierPayment));
            if (supplierId.HasValue) query = query.Where(d => d.SupplierId == supplierId.Value);

            var rows = await query
                .GroupBy(d => new { SupplierId = d.SupplierId.Value, d.DocType })
                .Select(g => new { g.Key.SupplierId, g.Key.DocType, Total = g.Sum(d => d.TotalAmount), Paid = g.Sum(d => d.PaidAmount) })
                .ToListAsync();

            return rows.GroupBy(r => r.SupplierId).ToDictionary(
                g => g.Key,
                g =>
                {
                    var purchase = g.FirstOrDefault(r => r.DocType == InventoryDocType.Purchase);
                    var payment = g.FirstOrDefault(r => r.DocType == InventoryDocType.SupplierPayment);
                    return (purchase?.Total ?? 0, purchase?.Paid ?? 0, payment?.Paid ?? 0);
                });
        }

        public Task<string> GetActiveEmployeeNameAsync(int id) =>
            _context.Employee.Where(e => e.Id == id && e.Status).Select(e => e.EmployeeName).FirstOrDefaultAsync();

        public async Task<Dictionary<int, string>> GetEmployeeNamesAsync(bool all)
        {
            var rows = await _context.Employee
                .Where(e => all || e.Status)
                .OrderBy(e => e.EmployeeName)
                .Select(e => new { e.Id, e.EmployeeName, Designation = e.Designation.DesignationName })
                .ToListAsync();
            return rows.ToDictionary(e => e.Id, e => string.IsNullOrEmpty(e.Designation) ? e.EmployeeName : $"{e.EmployeeName} ({e.Designation})");
        }

        // ---- Documents -----------------------------------------------------------------

        public Task<InventoryDocument> GetDocumentAsync(int id) =>
            _context.InventoryDocuments
                .Include(d => d.Store).Include(d => d.ToStore).Include(d => d.Supplier).Include(d => d.Employee)
                .Include(d => d.Lines).ThenInclude(l => l.Item).ThenInclude(i => i.Unit)
                .Include(d => d.Attachments)
                .Include(d => d.History)
                .AsSplitQuery()
                .FirstOrDefaultAsync(d => d.Id == id);

        public Task<InventoryDocument> GetDocumentForUpdateAsync(int id) =>
            _context.InventoryDocuments.AsTracking().Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id);

        public async Task<List<InventoryDocumentListItem>> SearchDocumentsAsync(InventoryDocumentFilter filter)
        {
            var query = _context.InventoryDocuments.AsQueryable();
            if (filter.DocType.HasValue) query = query.Where(d => d.DocType == filter.DocType.Value);
            if (filter.From.HasValue) query = query.Where(d => d.DocDate >= filter.From.Value.Date);
            if (filter.To.HasValue)
            {
                var end = filter.To.Value.Date.AddDays(1);
                query = query.Where(d => d.DocDate < end);
            }
            if (filter.Status.HasValue) query = query.Where(d => d.Status == filter.Status.Value);
            if (filter.StoreId.HasValue) query = query.Where(d => d.StoreId == filter.StoreId.Value || d.ToStoreId == filter.StoreId.Value);
            if (filter.SupplierId.HasValue) query = query.Where(d => d.SupplierId == filter.SupplierId.Value);
            if (filter.EmployeeId.HasValue) query = query.Where(d => d.EmployeeId == filter.EmployeeId.Value);
            if (filter.ItemId.HasValue) query = query.Where(d => d.Lines.Any(l => l.ItemId == filter.ItemId.Value));
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim().ToLower();
                query = query.Where(d => d.DocNo.ToLower().Contains(s)
                                         || (d.Reference != null && d.Reference.ToLower().Contains(s))
                                         || (d.Remarks != null && d.Remarks.ToLower().Contains(s)));
            }

            return await query
                .OrderByDescending(d => d.DocDate).ThenByDescending(d => d.Id)
                .Take(filter.Take)
                .Select(d => new InventoryDocumentListItem
                {
                    Id = d.Id,
                    DocType = d.DocType,
                    DocNo = d.DocNo,
                    DocDate = d.DocDate,
                    Status = d.Status,
                    StoreName = d.Store != null ? d.Store.Name : null,
                    ToStoreName = d.ToStore != null ? d.ToStore.Name : null,
                    SupplierName = d.Supplier != null ? d.Supplier.Name : null,
                    EmployeeName = d.Employee != null ? d.Employee.EmployeeName : null,
                    Reference = d.Reference,
                    Remarks = d.Remarks,
                    TotalAmount = d.TotalAmount,
                    PaidAmount = d.PaidAmount,
                    LineCount = d.Lines.Count,
                    TotalQuantity = d.Lines.Sum(l => l.Quantity),
                    CreatedBy = d.CreatedBy
                })
                .ToListAsync();
        }

        public Task<int> CountPendingDamageAsync() =>
            _context.InventoryDocuments.CountAsync(d => d.DocType == InventoryDocType.Damage && d.Status == InventoryDocStatus.Pending);

        public Task<string> GetLastDocNoAsync(string prefix) =>
            // Zero-padded numbers sort as text until a year passes 99999 entries; longer wins then.
            _context.InventoryDocuments
                .Where(d => d.DocNo.StartsWith(prefix))
                .OrderByDescending(d => d.DocNo.Length).ThenByDescending(d => d.DocNo)
                .Select(d => d.DocNo)
                .FirstOrDefaultAsync();

        public void AddDocument(InventoryDocument document) => _context.InventoryDocuments.Add(document);

        public void AddHistory(InventoryDocumentHistory history) => _context.InventoryDocumentHistories.Add(history);

        // ---- Stock ---------------------------------------------------------------------

        public async Task<List<InventoryBalance>> GetBalancesAsync(IEnumerable<int> itemIds = null)
        {
            var query = _context.InventoryMovements.AsQueryable();
            if (itemIds != null)
            {
                var ids = itemIds.Distinct().ToList();
                query = query.Where(m => ids.Contains(m.ItemId));
            }
            return await query
                .GroupBy(m => new { m.ItemId, m.StoreId })
                .Select(g => new InventoryBalance
                {
                    ItemId = g.Key.ItemId,
                    StoreId = g.Key.StoreId,
                    Quantity = g.Sum(m => m.Quantity),
                    Value = g.Sum(m => m.Value)
                })
                .ToListAsync();
        }

        public Task<List<InventoryMovement>> GetDocumentMovementsAsync(int documentId) =>
            _context.InventoryMovements.Where(m => m.DocumentId == documentId).OrderBy(m => m.Id).ToListAsync();

        public void AddMovements(IEnumerable<InventoryMovement> movements) => _context.InventoryMovements.AddRange(movements);

        public async Task<decimal> GetQuantityBeforeAsync(int itemId, int? storeId, DateTime before)
        {
            var query = _context.InventoryMovements.Where(m => m.ItemId == itemId && m.MovementDate < before);
            if (storeId.HasValue) query = query.Where(m => m.StoreId == storeId.Value);
            return await query.SumAsync(m => (decimal?)m.Quantity) ?? 0;
        }

        public async Task<List<InventoryLedgerRow>> GetLedgerRowsAsync(int itemId, int? storeId, DateTime from, DateTime toInclusive)
        {
            var start = from.Date;
            var end = toInclusive.Date.AddDays(1);
            var query = _context.InventoryMovements.Where(m => m.ItemId == itemId && m.MovementDate >= start && m.MovementDate < end);
            if (storeId.HasValue) query = query.Where(m => m.StoreId == storeId.Value);

            var rows = await query
                .OrderBy(m => m.MovementDate).ThenBy(m => m.Id)
                .Select(m => new
                {
                    m.DocumentId,
                    m.Document.DocNo,
                    m.Document.DocType,
                    m.MovementDate,
                    StoreName = m.Store.Name,
                    SupplierName = m.Document.Supplier != null ? m.Document.Supplier.Name : null,
                    EmployeeName = m.Document.Employee != null ? m.Document.Employee.EmployeeName : null,
                    FromStore = m.Document.Store != null ? m.Document.Store.Name : null,
                    ToStore = m.Document.ToStore != null ? m.Document.ToStore.Name : null,
                    m.Quantity,
                    m.Value,
                    m.IsReversal
                })
                .ToListAsync();

            return rows.Select(r => new InventoryLedgerRow
            {
                DocumentId = r.DocumentId,
                DocNo = r.DocNo,
                DocType = r.DocType,
                Date = r.MovementDate,
                StoreName = r.StoreName,
                Party = r.SupplierName ?? r.EmployeeName
                        ?? (r.DocType == InventoryDocType.Transfer ? $"{r.FromStore} → {r.ToStore}" : null),
                In = r.Quantity > 0 ? r.Quantity : 0,
                Out = r.Quantity < 0 ? -r.Quantity : 0,
                Value = r.Value,
                IsReversal = r.IsReversal
            }).ToList();
        }

        // ---- Reports -------------------------------------------------------------------

        public async Task<List<InventoryDamageReportRow>> GetDamageRowsAsync(DateTime from, DateTime toInclusive, int? storeId)
        {
            var start = from.Date;
            var end = toInclusive.Date.AddDays(1);
            var docs = _context.InventoryDocuments.Where(d => d.DocType == InventoryDocType.Damage && d.Status == InventoryDocStatus.Posted
                                                              && d.DocDate >= start && d.DocDate < end);
            if (storeId.HasValue) docs = docs.Where(d => d.StoreId == storeId.Value);

            var lines = await _context.InventoryDocumentLines
                .Where(l => docs.Any(d => d.Id == l.DocumentId))
                .Select(l => new
                {
                    l.DocumentId,
                    l.ItemId,
                    l.Document.DocNo,
                    l.Document.DocDate,
                    StoreName = l.Document.Store != null ? l.Document.Store.Name : null,
                    ItemName = l.Item.Name,
                    UnitName = l.Item.Unit.Name,
                    l.DamageReason,
                    l.Quantity,
                    l.Note
                })
                .ToListAsync();

            var values = await _context.InventoryMovements
                .Where(m => !m.IsReversal && docs.Any(d => d.Id == m.DocumentId))
                .GroupBy(m => new { m.DocumentId, m.ItemId })
                .Select(g => new { g.Key.DocumentId, g.Key.ItemId, Value = g.Sum(m => m.Value) })
                .ToListAsync();
            var byKey = values.ToDictionary(v => (v.DocumentId, v.ItemId), v => -v.Value);

            return lines
                .Select(l => new InventoryDamageReportRow
                {
                    DocumentId = l.DocumentId,
                    DocNo = l.DocNo,
                    Date = l.DocDate,
                    StoreName = l.StoreName,
                    ItemName = l.ItemName,
                    UnitName = l.UnitName,
                    Reason = l.DamageReason ?? InventoryDamageReason.Other,
                    Quantity = l.Quantity,
                    Note = l.Note,
                    Value = byKey.TryGetValue((l.DocumentId, l.ItemId), out var v) ? v : 0
                })
                .OrderBy(r => r.Date).ThenBy(r => r.DocNo)
                .ToList();
        }

        public async Task<List<InventoryIssueReportRow>> GetIssueRowsAsync(DateTime from, DateTime toInclusive, int? employeeId)
        {
            var start = from.Date;
            var end = toInclusive.Date.AddDays(1);
            var docs = _context.InventoryDocuments.Where(d => d.DocType == InventoryDocType.Issue && d.Status == InventoryDocStatus.Posted
                                                              && d.DocDate >= start && d.DocDate < end);
            if (employeeId.HasValue) docs = docs.Where(d => d.EmployeeId == employeeId.Value);

            var lines = await _context.InventoryDocumentLines
                .Where(l => docs.Any(d => d.Id == l.DocumentId))
                .Select(l => new
                {
                    l.DocumentId,
                    l.ItemId,
                    l.Document.DocNo,
                    l.Document.DocDate,
                    EmployeeName = l.Document.Employee != null ? l.Document.Employee.EmployeeName : null,
                    ItemName = l.Item.Name,
                    UnitName = l.Item.Unit.Name,
                    l.Quantity
                })
                .ToListAsync();

            var values = await _context.InventoryMovements
                .Where(m => !m.IsReversal && docs.Any(d => d.Id == m.DocumentId))
                .GroupBy(m => new { m.DocumentId, m.ItemId })
                .Select(g => new { g.Key.DocumentId, g.Key.ItemId, Value = g.Sum(m => m.Value) })
                .ToListAsync();
            var byKey = values.ToDictionary(v => (v.DocumentId, v.ItemId), v => -v.Value);

            return lines
                .Select(l => new InventoryIssueReportRow
                {
                    DocumentId = l.DocumentId,
                    DocNo = l.DocNo,
                    Date = l.DocDate,
                    EmployeeName = l.EmployeeName,
                    ItemName = l.ItemName,
                    UnitName = l.UnitName,
                    Quantity = l.Quantity,
                    Value = byKey.TryGetValue((l.DocumentId, l.ItemId), out var v) ? v : 0
                })
                .OrderBy(r => r.Date).ThenBy(r => r.DocNo)
                .ToList();
        }

        public Task SaveChangesAsync() => _context.SaveChangesAsync();

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable)
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync(isolationLevel);
                T result;
                try
                {
                    result = await work();
                }
                catch
                {
                    _context.ChangeTracker.Clear();
                    throw;
                }
                if (commit(result))
                {
                    await transaction.CommitAsync();
                }
                else
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                }
                return result;
            });
        }
    }
}
