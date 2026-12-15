using SMS.Entities.Accounting;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities
{
    /// <summary>A kind of expense (Finance › Expenses › Expense Types), booked to its own expense account.</summary>
    public class ExpenseType : CommonProps
    {
        [Required, StringLength(100), Display(Name = "Expense Type")]
        public string ExpenseTypeName { get; set; }

        [StringLength(300), Display(Name = "Description")]
        public string Description { get; set; }

        /// <summary>The expense account this type is booked to.</summary>
        [Display(Name = "Expense Account")]
        public int AccountHeadId { get; set; }

        public AccountHead AccountHead { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public List<Expense> Expenses { get; set; }
    }
}
