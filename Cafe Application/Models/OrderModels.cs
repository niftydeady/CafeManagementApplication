namespace CafeApplication.Models
{
    public class OrderRecord
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int? UserId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string PaymentCategory { get; set; } = "F2F";
        public string PaymentMethod { get; set; } = string.Empty;
        public string? PaymentReference { get; set; }
        public string OrderType { get; set; } = "Store Pickup";
        public string? CustomerNotes { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = "Preparing";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public List<OrderItemRecord> Items { get; set; } = new();
    }

    public class OrderItemRecord
    {
        public int MenuItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
    }
}
