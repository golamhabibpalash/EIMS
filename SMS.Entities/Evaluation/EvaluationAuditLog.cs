using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// Administrative audit trail for evaluation actions (period transitions, calculation, approval,
    /// publication, template changes). It MUST NOT record voter identity together with scores, nor
    /// anything that correlates a voter to a ballot — only authority-side actions.
    /// </summary>
    public class EvaluationAuditLog
    {
        public int Id { get; set; }

        public int? EvaluationPeriodId { get; set; }

        [Required, StringLength(80)]
        public string Action { get; set; }

        [StringLength(80)]
        public string EntityType { get; set; }

        public int? EntityId { get; set; }

        [StringLength(450)]
        public string PerformedBy { get; set; }

        public DateTime PerformedAt { get; set; }

        [StringLength(2000)]
        public string Details { get; set; }
    }
}
