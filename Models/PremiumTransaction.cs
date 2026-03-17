using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EDSG.Models
{
    public class PremiumTransaction
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [Required]
        [StringLength(50)]
        public string PlanType { get; set; }

        [StringLength(100)]
        public string? PlanName { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        public DateTime TransactionDate { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } // completed, pending, failed, refunded

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; }

        [StringLength(100)]
        public string? PaymentReference { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public bool AutoRenew { get; set; } = true;

        public string? PaymentDetails { get; set; }

        public string? InvoiceNumber { get; set; }

        public DateTime? RefundedAt { get; set; }

        public decimal? RefundAmount { get; set; }

        [NotMapped]
        public bool IsRefundable => Status == "completed" && RefundedAt == null;
    }
}