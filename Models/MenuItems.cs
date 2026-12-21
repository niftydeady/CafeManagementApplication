namespace CafeApplication.Models
{
    public abstract class MenuItemBase
    {
        private string _name = string.Empty;
        private decimal _price;

        public int MenuItemId { get; init; }

        public string Name
        {
            get => _name;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Menu item name cannot be empty.");
                _name = value.Trim();
            }
        }

        public decimal Price
        {
            get => _price;
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(Price), "Price cannot be negative.");
                _price = value;
            }
        }

        public string? Badge { get; set; }
        public string DietaryTag { get; set; } = "Made to order";
        public string Description { get; set; } = string.Empty;
        public bool IsAvailable { get; set; } = true;

        public abstract string Category { get; }

        public abstract string GetPreparationNote();

        public virtual string GetDisplayPrice() => $"₱{Price:N2}";

        public virtual string GetCardFooterTag() => $"{DietaryTag} • {GetPreparationNote()}";

        public static MenuItemBase CreateFromRecord(
            int id, string name, string category, string? badge,
            string dietaryTag, string description, decimal price, bool isAvailable)
        {
            MenuItemBase item = category.Trim().ToLowerInvariant() switch
            {
                "coffee" => new CoffeeItem
                {
                    MenuItemId = id,
                    EspressoShots = 2,
                    RoastProfile = "Medium-Dark House Roast"
                },
                "beverages" => new BeverageItem
                {
                    MenuItemId = id,
                    IsServedChilled = true
                },
                "food" => new FoodItem
                {
                    MenuItemId = id,
                    IsServedWarm = true
                },
                "desserts" => new DessertItem
                {
                    MenuItemId = id,
                    BakedFreshDaily = true
                },
                _ => new CoffeeItem { MenuItemId = id }
            };

            item.Name = name;
            item.Badge = badge;
            item.DietaryTag = dietaryTag;
            item.Description = description;
            item.Price = price;
            item.IsAvailable = isAvailable;
            return item;
        }
    }

    public class CoffeeItem : MenuItemBase
    {
        public int EspressoShots { get; set; } = 2;
        public string RoastProfile { get; set; } = "House Espresso";

        public override string Category => "Coffee";

        public override string GetPreparationNote() => $"{EspressoShots}-shot {RoastProfile}";
    }

    public class BeverageItem : MenuItemBase
    {
        public bool IsServedChilled { get; set; } = true;

        public override string Category => "Beverages";

        public override string GetPreparationNote() => IsServedChilled ? "Hand-shaken over ice" : "Steeped to order";
    }

    public class FoodItem : MenuItemBase
    {
        public bool IsServedWarm { get; set; } = true;

        public override string Category => "Food";

        public override string GetPreparationNote() => IsServedWarm ? "Pressed & served warm" : "Prepared fresh";
    }

    public class DessertItem : MenuItemBase
    {
        public bool BakedFreshDaily { get; set; } = true;

        public override string Category => "Desserts";

        public override string GetPreparationNote() => BakedFreshDaily ? "Small-batch morning bake" : "Pastry case";
    }
}
