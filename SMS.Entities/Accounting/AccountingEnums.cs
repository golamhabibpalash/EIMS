namespace SMS.Entities.Accounting
{
    /// <summary>The five classic account classes. Assets and expenses grow on the debit side; the rest on the credit side.</summary>
    public enum AccountType
    {
        Asset = 1,
        Liability = 2,
        Equity = 3,
        Income = 4,
        Expense = 5
    }

    /// <summary>
    /// Receipt = money in (debit cash/bank), Payment = money out (credit cash/bank),
    /// Contra = between two cash/bank accounts, Journal = any balanced entry.
    /// </summary>
    public enum VoucherType
    {
        Receipt = 1,
        Payment = 2,
        Journal = 3,
        Contra = 4
    }

    /// <summary>Where a voucher came from. Non-manual vouchers are owned by their source record.</summary>
    public enum VoucherSource
    {
        Manual = 0,
        FeeCollection = 1,
        Expense = 2,
        /// <summary>The amount paid at purchase on an Inventory › Purchases entry.</summary>
        InventoryPurchase = 3,
        /// <summary>An Inventory › Supplier payment.</summary>
        InventorySupplierPayment = 4,
        /// <summary>A Finance › Donations receipt.</summary>
        Donation = 5
    }
}
