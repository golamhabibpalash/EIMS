using SMS.DAL.Contracts.Base;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    /// <summary>Data access for the Inventory module (setup, documents, stock movements, reports).</summary>
    public interface IInventoryRepository : IRepository<InventoryItem>
    {
        // Settings
        Task<InventorySetting> GetSettingsAsync();
        Task<InventorySetting> GetSettingsForUpdateAsync();
        void AddSettings(InventorySetting settings);

        // Stores, categories, units
        Task<List<InventoryStore>> GetStoresAsync();
        Task<InventoryStore> GetStoreForUpdateAsync(int id);
        Task<bool> StoreNameExistsAsync(string name, int exceptId);
        Task<bool> StoreIsUsedAsync(int id);
        void AddStore(InventoryStore store);
        void RemoveStore(InventoryStore store);

        Task<List<InventoryCategory>> GetCategoriesAsync();
        Task<InventoryCategory> GetCategoryForUpdateAsync(int id);
        Task<bool> CategoryNameExistsAsync(string name, int exceptId);
        Task<bool> CategoryIsUsedAsync(int id);
        void AddCategory(InventoryCategory category);
        void RemoveCategory(InventoryCategory category);

        Task<List<InventoryUnit>> GetUnitsAsync();
        Task<InventoryUnit> GetUnitForUpdateAsync(int id);
        Task<bool> UnitNameExistsAsync(string name, int exceptId);
        Task<bool> UnitIsUsedAsync(int id);
        void AddUnit(InventoryUnit unit);
        void RemoveUnit(InventoryUnit unit);

        // Items
        Task<List<InventoryItem>> GetItemsAsync();
        Task<InventoryItem> GetItemAsync(int id);
        Task<InventoryItem> GetItemForUpdateAsync(int id);
        Task<bool> ItemCodeExistsAsync(string code, int exceptId);
        Task<bool> ItemIsUsedAsync(int id);
        Task<int> GetMaxItemIdAsync();
        void AddItem(InventoryItem item);
        void RemoveItem(InventoryItem item);

        // Suppliers
        Task<List<InventorySupplier>> GetSuppliersAsync();
        Task<InventorySupplier> GetSupplierForUpdateAsync(int id);
        Task<bool> SupplierNameExistsAsync(string name, int exceptId);
        Task<bool> SupplierIsUsedAsync(int id);
        void AddSupplier(InventorySupplier supplier);
        void RemoveSupplier(InventorySupplier supplier);
        /// <summary>Per supplier: (purchased, paid at purchase, paid later) over documents that are not cancelled.</summary>
        Task<Dictionary<int, (decimal Purchased, decimal PaidAtPurchase, decimal Payments)>> GetSupplierTotalsAsync(int? supplierId = null);

        /// <summary>Name of an active employee, or null when missing / inactive.</summary>
        Task<string> GetActiveEmployeeNameAsync(int id);

        /// <summary>Employees to choose from: id → "Name (Designation)". Active ones only, unless all = true.</summary>
        Task<Dictionary<int, string>> GetEmployeeNamesAsync(bool all);

        // Documents
        Task<InventoryDocument> GetDocumentAsync(int id);
        Task<InventoryDocument> GetDocumentForUpdateAsync(int id);
        Task<List<InventoryDocumentListItem>> SearchDocumentsAsync(InventoryDocumentFilter filter);
        Task<int> CountPendingDamageAsync();
        Task<string> GetLastDocNoAsync(string prefix);
        void AddDocument(InventoryDocument document);
        void AddHistory(InventoryDocumentHistory history);

        // Stock
        /// <summary>Σ quantity and value per item and store, for the given items (all items when null).</summary>
        Task<List<InventoryBalance>> GetBalancesAsync(IEnumerable<int> itemIds = null);
        Task<List<InventoryMovement>> GetDocumentMovementsAsync(int documentId);
        void AddMovements(IEnumerable<InventoryMovement> movements);
        /// <summary>Quantity of an item before <paramref name="before"/> (one store or all).</summary>
        Task<decimal> GetQuantityBeforeAsync(int itemId, int? storeId, DateTime before);
        Task<List<InventoryLedgerRow>> GetLedgerRowsAsync(int itemId, int? storeId, DateTime from, DateTime toInclusive);

        // Reports
        Task<List<InventoryDamageReportRow>> GetDamageRowsAsync(DateTime from, DateTime toInclusive, int? storeId);
        Task<List<InventoryIssueReportRow>> GetIssueRowsAsync(DateTime from, DateTime toInclusive, int? employeeId);

        Task SaveChangesAsync();

        /// <summary>Runs <paramref name="work"/> in one database transaction (retry-safe); commits only when <paramref name="commit"/> says so.</summary>
        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable);
    }
}
