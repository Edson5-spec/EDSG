using EDSG.Controllers;
using EDSG.Data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EDSG.Models
{
    public class PremiumManageViewModel
    {
        public string CurrentPlan { get; set; }
        public bool IsPremium { get; set; }
        public DateTime? PremiumExpiryDate { get; set; }
        public int DaysRemaining { get; set; }
        public bool AutoRenew { get; set; }
        public PremiumStatus PremiumStatus { get; set; }
        public string StripeSubscriptionId { get; set; }
        public List<PremiumTransaction> Transactions { get; set; }
        public List<PricingPlan> AvailablePlans { get; set; }

        [NotMapped]
        public int ProgressPercentage
        {
            get
            {
                if (!PremiumExpiryDate.HasValue) return 0;

                var totalDays = 365; // Aproximado para um ano
                var daysPassed = totalDays - DaysRemaining;
                return Math.Min(100, Math.Max(0, (int)((double)daysPassed / totalDays * 100)));
            }
        }

        [NotMapped]
        public string StatusBadgeClass
        {
            get
            {
                return PremiumStatus switch
                {
                    PremiumStatus.Ativo => DaysRemaining <= 7 ? "status-expiring" : "status-active",
                    PremiumStatus.Cancelado => "status-canceled",
                    PremiumStatus.Expirado => "status-expired",
                    _ => "status-inactive"
                };
            }
        }

        [NotMapped]
        public string StatusText
        {
            get
            {
                return PremiumStatus switch
                {
                    PremiumStatus.Ativo => DaysRemaining <= 7 ? "A expirar em breve" : "Ativo",
                    PremiumStatus.Cancelado => "Cancelado",
                    PremiumStatus.Expirado => "Expirado",
                    PremiumStatus.Suspenso => "Suspenso",
                    _ => "Inativo"
                };
            }
        }

        [NotMapped]
        public string StatusIcon
        {
            get
            {
                return PremiumStatus switch
                {
                    PremiumStatus.Ativo => DaysRemaining <= 7 ? "bi-exclamation-triangle" : "bi-check-circle",
                    PremiumStatus.Cancelado => "bi-x-circle",
                    PremiumStatus.Expirado => "bi-clock-history",
                    _ => "bi-dash-circle"
                };
            }
        }
    }

    public class PremiumTransactionViewModel
    {
        public int Id { get; set; }
        public string PlanType { get; set; }
        public string PlanName { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }
        public string Status { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentReference { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }

    public class PricingPlan
    {
        public string Name { get; set; }
        public string Id { get; set; }
        public decimal Price { get; set; }
        public string Period { get; set; }
        public string Description { get; set; }
        public List<string> Features { get; set; } = new();
        public bool IsPopular { get; set; }
        public string Icon { get; set; } = "bi-star";
        public string Color { get; set; } = "primary";
        public string? Savings { get; set; }
        public string? BadgeText { get; set; }
        public string? BadgeColor { get; set; }
    }
}