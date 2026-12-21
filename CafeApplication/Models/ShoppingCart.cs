namespace CafeApplication.Models
{
    public class CartItem
    {
        private int _quantity;

        public MenuItemBase Item { get; }

        public int Quantity
        {
            get => _quantity;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(Quantity), "Quantity cannot be negative.");
                _quantity = value;
            }
        }

        public decimal Subtotal => Item.Price * Quantity;

        public CartItem(MenuItemBase item, int quantity = 1)
        {
            Item = item ?? throw new ArgumentNullException(nameof(item));
            Quantity = quantity;
        }
    }

    public class ShoppingCart
    {
        private readonly List<CartItem> _items = new();

        public event Action? CartChanged;

        public IReadOnlyList<CartItem> Items => _items.AsReadOnly();
        public bool IsEmpty => _items.Count == 0;
        public int TotalQuantity => _items.Sum(i => i.Quantity);
        public decimal Subtotal => _items.Sum(i => i.Subtotal);

        public void AddItem(MenuItemBase menuItem)
        {
            var existing = _items.FirstOrDefault(c => c.Item.MenuItemId == menuItem.MenuItemId);
            if (existing != null)
                existing.Quantity++;
            else
                _items.Add(new CartItem(menuItem, 1));

            CartChanged?.Invoke();
        }

        public void IncrementItem(int menuItemId)
        {
            var existing = _items.FirstOrDefault(c => c.Item.MenuItemId == menuItemId);
            if (existing != null)
            {
                existing.Quantity++;
                CartChanged?.Invoke();
            }
        }

        public void DecrementItem(int menuItemId)
        {
            var existing = _items.FirstOrDefault(c => c.Item.MenuItemId == menuItemId);
            if (existing != null)
            {
                existing.Quantity--;
                if (existing.Quantity <= 0)
                    _items.Remove(existing);

                CartChanged?.Invoke();
            }
        }

        public void Clear()
        {
            _items.Clear();
            CartChanged?.Invoke();
        }

        public decimal CalculateDiscount(CafeUserBase user)
        {
            if (Subtotal >= 500m)
                return Math.Round(Subtotal * user.GetMemberDiscountRate(), 2);
            return 0m;
        }

        public decimal CalculateFinalTotal(CafeUserBase user) => Subtotal - CalculateDiscount(user);
    }
}
