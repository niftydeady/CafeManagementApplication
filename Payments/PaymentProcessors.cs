using CafeApplication.Models;

namespace CafeApplication.Payments
{
    public interface IPaymentProcessor
    {
        string PaymentCategory { get; }
        IReadOnlyList<string> SupportedChannels { get; }
        string ReferenceLabel { get; }
        string ReferencePlaceholder { get; }
        (bool IsValid, string ErrorMessage) Validate(string channel, string? referenceInput);
        void ApplyPaymentDetails(OrderRecord order, string channel, string? referenceInput);
    }

    public abstract class PaymentProcessorBase : IPaymentProcessor
    {
        public abstract string PaymentCategory { get; }
        public abstract IReadOnlyList<string> SupportedChannels { get; }
        public abstract string ReferenceLabel { get; }
        public abstract string ReferencePlaceholder { get; }

        public abstract (bool IsValid, string ErrorMessage) Validate(string channel, string? referenceInput);
        public abstract void ApplyPaymentDetails(OrderRecord order, string channel, string? referenceInput);

        public static string GenerateOrderNumber() =>
            $"CB-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
    }

    public class CashCounterPaymentProcessor : PaymentProcessorBase
    {
        public override string PaymentCategory => "Cash";

        public override IReadOnlyList<string> SupportedChannels { get; } =
            new[] { "Cash at Store Counter" };

        public override string ReferenceLabel => "Cash Counter Note (Optional):";
        public override string ReferencePlaceholder => "e.g., Pay cash at register (need change for ₱500)";

        public override (bool IsValid, string ErrorMessage) Validate(string channel, string? referenceInput)
        {
            if (string.IsNullOrWhiteSpace(channel))
                return (false, "Please choose a cash payment option.");
            return (true, string.Empty);
        }

        public override void ApplyPaymentDetails(OrderRecord order, string channel, string? referenceInput)
        {
            order.PaymentCategory = PaymentCategory;
            order.PaymentMethod = channel;
            order.PaymentReference = string.IsNullOrWhiteSpace(referenceInput) ? "Pay Cash at Counter" : referenceInput.Trim();
            order.PaymentStatus = "Pending (Pay Cash at Store)";
        }
    }

    public class F2FDeliveryPaymentProcessor : PaymentProcessorBase
    {
        public override string PaymentCategory => "F2F";

        public override IReadOnlyList<string> SupportedChannels { get; } =
            new[] { "F2F — Cash on Delivery (COD)", "F2F — Rider Mobile Tap / POS" };

        public override string ReferenceLabel => "Delivery F2F Note (Optional):";
        public override string ReferencePlaceholder => "e.g., Exact cash ready, or bring change for ₱1,000";

        public override (bool IsValid, string ErrorMessage) Validate(string channel, string? referenceInput)
        {
            if (string.IsNullOrWhiteSpace(channel))
                return (false, "Please choose a Face-to-Face delivery payment method.");
            return (true, string.Empty);
        }

        public override void ApplyPaymentDetails(OrderRecord order, string channel, string? referenceInput)
        {
            order.PaymentCategory = PaymentCategory;
            order.PaymentMethod = channel;
            order.PaymentReference = string.IsNullOrWhiteSpace(referenceInput) ? "F2F on Delivery" : referenceInput.Trim();
            order.PaymentStatus = "Pending (F2F on Delivery)";
        }
    }

    public class CashlessPaymentProcessor : PaymentProcessorBase
    {
        public override string PaymentCategory => "Cashless";

        public override IReadOnlyList<string> SupportedChannels { get; } =
            new[] { "GCash", "Maya", "Credit / Debit Card", "Online Bank Transfer" };

        public override string ReferenceLabel => "Cashless Reference No. / Card Last 4 Digits (Required):";
        public override string ReferencePlaceholder => "e.g., GCash Ref #90128471 or Card ending 4242";

        public override (bool IsValid, string ErrorMessage) Validate(string channel, string? referenceInput)
        {
            if (string.IsNullOrWhiteSpace(channel))
                return (false, "Please select a cashless payment channel.");
            if (string.IsNullOrWhiteSpace(referenceInput) || referenceInput.Trim().Length < 4)
                return (false, "Please enter a valid Cashless Reference Number or Card Last 4 Digits.");
            return (true, string.Empty);
        }

        public override void ApplyPaymentDetails(OrderRecord order, string channel, string? referenceInput)
        {
            order.PaymentCategory = PaymentCategory;
            order.PaymentMethod = channel;
            order.PaymentReference = referenceInput!.Trim();
            order.PaymentStatus = "Paid (Cashless)";
        }
    }
}
