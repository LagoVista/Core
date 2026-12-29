using LagoVista.Core.Models;
using System.Threading.Tasks;

namespace LagoVista.Core.Interfaces
{
    public enum BillingEventType
    {
        AudioGeneration,
        VideoAvatarCreated,
        VideoGenerationStandard,
        VideoGenerationPremium,
        VideoAssembly
    }

    public interface IBillingEventRecorder
    {
        Task<GuidString36> RecordUsageAsync(BillingEventType eventType, GuidString36 subscriptionId, double quantity, string note, EntityHeader org, EntityHeader user);
        Task<GuidString36> RecordUsageAsync(BillingEventType eventType, double quantity, string note, EntityHeader org, EntityHeader user);
        Task<GuidString36> RecordUsageAsync(BillingEventType eventType, double quantity, BillingUsageContext ctx);
        /// <summary>Record one logical usage event with a caller-stable key, safe to retry without another charge.</summary>
        Task<GuidString36> RecordUsageAsync(BillingEventType eventType, double quantity, string note, EntityHeader org, EntityHeader user, string idempotencyKey);

    }

    public class BillingUsageContext
    {
        public GuidString36? subscriptionId { get; set; }
        public EntityHeader Organization { get; set; }
        public EntityHeader User { get; set; }
        public string Note { get; set; }
        public string IdempotencyKey { get; set; }
        public string IntelligenceProductId { get; set; }

        public static BillingUsageContext ForIntelligence(string productId, string note, EntityHeader org, EntityHeader user, string idempotencyKey)
        {
            if (!System.Guid.TryParse(productId, out var id) || id == System.Guid.Empty)
                throw new System.InvalidOperationException("Missing registry product for intelligence usage.");
            if (string.IsNullOrWhiteSpace(idempotencyKey))
                throw new System.ArgumentException("Usage requires a stable key.", nameof(idempotencyKey));
            return new BillingUsageContext { IntelligenceProductId = id.ToString("D"), Note = note,
                Organization = org, User = user, IdempotencyKey = idempotencyKey };
        }
    }
}
