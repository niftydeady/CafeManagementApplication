using CafeApplication.Models;

namespace CafeApplication.Data
{
    public interface ICafeRepository
    {
        bool IsConnected { get; }
        string LastError { get; }

        void EnsureDatabaseReady();
        CustomerAccount? AuthenticateUser(string emailOrName, string password);
        (bool Success, string Message, CustomerAccount? User) RegisterUser(string fullName, string email, string? phone, string password);
        List<MenuItemBase> GetMenuItems();
        (bool Success, string Message) SaveOrder(OrderRecord order);
        List<OrderRecord> GetOrdersForUser(int? userId);
    }
}
