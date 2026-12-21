namespace CafeApplication.Models
{
    public class OrderRecord
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int? UserId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string PaymentCategory { get; set; } = "Cashless";
        public string PaymentMethod { get; set; } = string.Empty;
        public string? PaymentReference { get; set; }
        public string OrderType { get; set; } = "Store Pickup";
        public string? CustomerNotes { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = "Preparing";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string ItemsSummary { get; set; } = string.Empty;
        public List<OrderItemRecord> Items { get; set; } = new();

        public string? DeliveryAddress { get; set; }
        public string? DeliveryBranch { get; set; }
        public double? DeliveryLatitude { get; set; }
        public double? DeliveryLongitude { get; set; }
        public decimal? DeliveryDistanceKm { get; set; }
        public decimal DeliveryFee { get; set; }
        public int? EstimatedDeliveryMinutes { get; set; }

        public bool IsAtStoreOrder =>
            !OrderType.Equals("Local Delivery", StringComparison.OrdinalIgnoreCase);

        public decimal ItemsSubtotal =>
            Items.Count > 0 ? Items.Sum(i => i.UnitPrice * i.Quantity) : Math.Max(0m, TotalAmount - DeliveryFee);

        public decimal DiscountAmount =>
            Items.Count > 0 ? Math.Max(0m, ItemsSubtotal + DeliveryFee - TotalAmount) : 0m;
    }

    public class OrderItemRecord
    {
        public int MenuItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }

    public class SalesSummary
    {
        public decimal TotalRevenue { get; set; }
        public decimal TodayRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int TodayOrders { get; set; }
        public int PreparingOrders { get; set; }
        public int CompletedOrders { get; set; }
        public int CancelledOrders { get; set; }
        public decimal AverageOrderValue { get; set; }
        public decimal OnlineRevenue { get; set; }
        public decimal F2FRevenue { get; set; }
        public string TopSellingItem { get; set; } = "No sales yet";
        public int ActiveMenuItemsCount { get; set; }
        public int TotalMenuItemsCount { get; set; }
    }
}
