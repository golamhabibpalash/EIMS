using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    /// <summary>
    /// Inventory: setup (settings, stores, categories, units, items, suppliers), stock documents
    /// (purchase, issue, transfer, damage &amp; wastage with approval, adjustment, supplier payment),
    /// the stock ledger and reports. Rules: SMS.BLL/Managers/Inventory/InventoryRules.cs.
    /// </summary>
    public interface IInventoryManager
    {
        // Settings
        /// <summary>The settings row, or the defaults when the school has none yet.</summary>
        Task<InventorySetting> GetSettingsAsync();
        Task<InventoryResult> SaveSettingsAsync(InventorySetting input, string user);

        // Stores, categories, units
        Task<List<InventoryStore>> GetStoresAsync();
        Task<InventoryResult> SaveStoreAsync(InventoryStore input, string user);
        Task<InventoryResult> DeleteStoreAsync(int id);
        Task<List<InventoryCategory>> GetCategoriesAsync();
        Task<InventoryResult> SaveCategoryAsync(InventoryCategory input, string user);
        Task<InventoryResult> DeleteCategoryAsync(int id);
        Task<List<InventoryUnit>> GetUnitsAsync();
        Task<InventoryResult> SaveUnitAsync(InventoryUnit input, string user);
        Task<InventoryResult> DeleteUnitAsync(int id);

        // Items
        Task<List<InventoryItem>> GetItemsAsync();
        Task<InventoryItem> GetItemAsync(int id);
        Task<InventoryResult> SaveItemAsync(InventoryItem input, string user);
        Task<InventoryResult> DeleteItemAsync(int id);

        // Suppliers
        Task<List<InventorySupplierRow>> GetSupplierRowsAsync();
        Task<InventorySupplierRow> GetSupplierRowAsync(int id);
        Task<InventoryResult> SaveSupplierAsync(InventorySupplier input, string user);
        Task<InventoryResult> DeleteSupplierAsync(int id);

        /// <summary>Employees items can be issued to: id → "Name (Designation)". Active only, unless all = true (report filters).</summary>
        Task<Dictionary<int, string>> GetEmployeeNamesAsync(bool all = false);

        // Documents
        /// <summary>
        /// Records a purchase, issue, transfer, damage, adjustment or supplier payment. Stock moves at
        /// once, except damage when approval is required (it waits as Pending). Money paid is posted to
        /// Accounts best-effort afterwards; a posting problem comes back as a warning, never a failure.
        /// </summary>
        Task<InventoryResult> CreateDocumentAsync(InventoryDocumentInput input, string user, DateTime today);
        Task<InventoryResult> ApproveDamageAsync(int id, string note, string user);
        Task<InventoryResult> RejectDamageAsync(int id, string note, string user);
        /// <summary>Withdraws a document: posted stock is put back by reversing movements and its voucher is cancelled.</summary>
        Task<InventoryResult> CancelDocumentAsync(int id, string reason, string user);
        Task<List<InventoryDocumentListItem>> SearchDocumentsAsync(InventoryDocumentFilter filter);
        Task<InventoryDocument> GetDocumentAsync(int id);
        Task<int> CountPendingDamageAsync();

        // Stock and reports
        /// <summary>Stock per item (all stores together) or per item in one store. Includes zero-stock active items.</summary>
        Task<List<InventoryStockRow>> GetStockAsync(int? storeId = null, int? categoryId = null, bool lowOnly = false);
        /// <summary>Total quantity on hand per store (all items).</summary>
        Task<Dictionary<int, decimal>> GetStoreQuantitiesAsync();
        /// <summary>Quantity on hand for the entry forms: store id → item id → quantity.</summary>
        Task<Dictionary<int, Dictionary<int, decimal>>> GetAvailableAsync();
        Task<InventoryLedgerReport> GetLedgerAsync(int itemId, int? storeId, DateTime from, DateTime to);
        Task<List<InventoryDamageReportRow>> GetDamageReportAsync(DateTime from, DateTime to, int? storeId);
        Task<List<InventoryIssueReportRow>> GetIssueReportAsync(DateTime from, DateTime to, int? employeeId);
    }
}
