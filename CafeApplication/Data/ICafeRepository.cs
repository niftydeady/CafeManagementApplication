using CafeApplication.Models;

namespace CafeApplication.Data
{
    public interface ICafeRepository
    {
        bool IsConnected { get; }
        string LastError { get; }

        void EnsureDatabaseReady();
        CafeUserBase? AuthenticateUser(string emailOrName, string password);
        (bool Success, string Message, CustomerAccount? User) RegisterUser(string fullName, string email, string? phone, string password);
        List<MenuItemBase> GetMenuItems(bool includeUnavailable = false);
        (bool Success, string Message, MenuItemBase? Item) AddMenuItem(string name, string category, string? badge, string dietaryTag, string description, decimal price, bool isAvailable);
        (bool Success, string Message) UpdateMenuItem(int menuItemId, string name, string category, string? badge, string dietaryTag, string description, decimal price, bool isAvailable);
        (bool Success, string Message) DeleteMenuItem(int menuItemId);
        (bool Success, string Message) SaveOrder(OrderRecord order);
        List<OrderRecord> GetOrdersForUser(int? userId);
        List<OrderRecord> GetAllOrders();
        (bool Success, string Message) UpdateOrderStatus(int orderId, string orderStatus, string paymentStatus);
        (bool Success, string Message) UpdateOrderPaymentDetails(int orderId, string paymentCategory, string paymentMethod, string? paymentReference, string paymentStatus);
        (bool Success, string Message) AdjustLoyaltyPoints(int userId, int pointDelta);
        SalesSummary GetSalesSummary();
    }
}
