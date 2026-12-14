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

    public class F2FCounterPaymentProcessor : PaymentProcessorBase
    {
        public override string PaymentCategory => "F2F";

        public override IReadOnlyList<string> SupportedChannels { get; } =
            new[] { "Cash at Counter", "In-Store Card / Tap Terminal" };

        public override string ReferenceLabel => "F2F Counter Note (Optional):";
        public override string ReferencePlaceholder => "Pay directly at the CafeBrew register upon arrival";

        public override (bool IsValid, string ErrorMessage) Validate(string channel, string? referenceInput)
        {
            if (string.IsNullOrWhiteSpace(channel))
                return (false, "Please choose a Face-to-Face counter payment method.");
            return (true, string.Empty);
        }

        public override void ApplyPaymentDetails(OrderRecord order, string channel, string? referenceInput)
        {
            order.PaymentCategory = PaymentCategory;
            order.PaymentMethod = channel;
            order.PaymentReference = string.IsNullOrWhiteSpace(referenceInput) ? "Pay at Counter" : referenceInput.Trim();
            order.PaymentStatus = "Pending (Pay at Counter)";
        }
    }

    public class OnlinePaymentProcessor : PaymentProcessorBase
    {
        public override string PaymentCategory => "Online";

        public override IReadOnlyList<string> SupportedChannels { get; } =
            new[] { "GCash", "Maya", "Credit / Debit Card", "Online Bank Transfer" };

        public override string ReferenceLabel => "Online Reference No. / Card Last 4 Digits (Required):";
        public override string ReferencePlaceholder => "e.g., GCash Ref #90128471 or Card ending 4242";

        public override (bool IsValid, string ErrorMessage) Validate(string channel, string? referenceInput)
        {
            if (string.IsNullOrWhiteSpace(channel))
                return (false, "Please select an online payment channel.");
            if (string.IsNullOrWhiteSpace(referenceInput) || referenceInput.Trim().Length < 4)
                return (false, "Please enter a valid Online Payment Reference Number or Card Last 4 Digits.");
            return (true, string.Empty);
        }

        public override void ApplyPaymentDetails(OrderRecord order, string channel, string? referenceInput)
        {
            order.PaymentCategory = PaymentCategory;
            order.PaymentMethod = channel;
            order.PaymentReference = referenceInput!.Trim();
            order.PaymentStatus = "Paid (Online)";
        }
    }
}
