namespace CafeApplication.Models
{
    public abstract class CafeUserBase
    {
        private string _fullName = "Guest";

        public int? UserId { get; protected set; }

        public string FullName
        {
            get => _fullName;
            protected set => _fullName = string.IsNullOrWhiteSpace(value) ? "Guest" : value.Trim();
        }

        public string Email { get; protected set; } = string.Empty;
        public string? Phone { get; protected set; }
        public DateTime CreatedAt { get; protected set; } = DateTime.Now;

        public abstract bool IsRegisteredMember { get; }
        public virtual bool IsAdmin => false;
        public virtual string Role => "Guest";

        public abstract string GetNavbarLabel();
        public abstract string GetCheckoutDefaultName();
        public virtual decimal GetMemberDiscountRate() => 0.00m;
    }

    public class CustomerAccount : CafeUserBase
    {
        public int LoyaltyPoints { get; private set; }

        public CustomerAccount(int userId, string fullName, string email, string? phone, DateTime createdAt, int loyaltyPoints = 0)
        {
            UserId = userId;
            FullName = fullName;
            Email = email;
            Phone = phone;
            CreatedAt = createdAt;
            LoyaltyPoints = Math.Max(0, loyaltyPoints);
        }

        public override bool IsRegisteredMember => true;
        public override string Role => "Customer";

        public static int CalculateEarnedLoyaltyPoints(decimal orderTotal) =>
            (int)Math.Floor(Math.Max(0m, orderTotal) / 25m);

        public void AddLoyaltyPoints(decimal orderTotal)
        {
            LoyaltyPoints += CustomerAccount.CalculateEarnedLoyaltyPoints(orderTotal);
        }

        public bool TryRedeemLoyaltyPoints(int points)
        {
            if (points <= 0 || points > LoyaltyPoints)
                return false;

            LoyaltyPoints -= points;
            return true;
        }

        public override string GetNavbarLabel()
        {
            string firstName = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? FullName;
            return $"Hi, {firstName} (Orders)";
        }

        public override string GetCheckoutDefaultName() => FullName;

        public override decimal GetMemberDiscountRate() => 0.05m;
    }

    public class AdminAccount(int userId, string fullName, string email, string? phone, DateTime createdAt, int loyaltyPoints = 0)
        : CustomerAccount(userId, fullName, email, phone, createdAt, loyaltyPoints)
    {
        public override bool IsAdmin => true;
        public override string Role => "Admin";

        public override string GetNavbarLabel() => "Admin • Orders";

        public override decimal GetMemberDiscountRate() => 0.00m;
    }

    public class GuestAccount : CafeUserBase
    {
        public GuestAccount()
        {
            UserId = null;
            FullName = "Walk-In Guest";
        }

        public override bool IsRegisteredMember => false;

        public override string GetNavbarLabel() => "Sign In";

        public override string GetCheckoutDefaultName() => "Walk-In Guest";
    }
}
