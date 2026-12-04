using Dapper.Contrib.Extensions;

namespace Shared.Models
{
    [Table("SubscriptionPlan")]
    public class SubscriptionPlan
    {
        [ExplicitKey]
        public int Id { get; set; }
        public string Name { get; set; }
        public string Duration { get; set; }
        public decimal Amount { get; set; }
        public int FreeTrialDuration { get; set; }
        public int NumberOfLicences { get; set; }
        public string Description { get; set; }
        public string PriceId { get; set; }
        public DateTime DateCreated { get; set; }
        public long CreatedBy { get; set; }
        public bool IsActive { get; set; }
        public string PlanId { get; set; }
        public int MinSeats { get; set; }
        public decimal? PricePerSeatPerYear { get; set; }
        public bool AllowTrial { get; set; }
        public bool IsEnterprise { get; set; }
        public string StripePaymentLinkUrl { get; set; }
    }
}
