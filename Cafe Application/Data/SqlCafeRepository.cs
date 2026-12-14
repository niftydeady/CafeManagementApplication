using System.Security.Cryptography;
using System.Text;
using CafeApplication.Models;
using Microsoft.Data.SqlClient;

namespace CafeApplication.Data
{
    public class SqlCafeRepository : ICafeRepository
    {
        private static readonly string[] CandidateServers =
        {
            @"(localdb)\MSSQLLocalDB",
            @".\SQLEXPRESS",
            @"localhost"
        };

        private string _activeServer = @"(localdb)\MSSQLLocalDB";
        private readonly List<OrderRecord> _offlineOrders = new();
        private readonly List<(int Id, string FullName, string Email, string? Phone, string PasswordHash, DateTime CreatedAt)> _offlineUsers = new()
        {
            (1, "CafeBrew Member", "admin@cafebrew.ph", "0917-555-0199", HashPassword("Cafe1234"), DateTime.Now)
        };

        public bool IsConnected { get; private set; }
        public string LastError { get; private set; } = string.Empty;

        private string BuildConnectionString(string databaseName) =>
            $"Server={_activeServer};Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True;Connection Timeout=3;";

        private static string HashPassword(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes("CafeBrewSalt2026::" + password));
            return Convert.ToHexString(bytes);
        }

        public void EnsureDatabaseReady()
        {
            foreach (var server in CandidateServers)
            {
                try
                {
                    _activeServer = server;
                    using (var masterConn = new SqlConnection(BuildConnectionString("master")))
                    {
                        masterConn.Open();
                        using var cmd = new SqlCommand("IF DB_ID('CafeBrewDB') IS NULL CREATE DATABASE CafeBrewDB;", masterConn);
                        cmd.ExecuteNonQuery();
                    }

                    using var conn = new SqlConnection(BuildConnectionString("CafeBrewDB"));
                    conn.Open();

                    string initTables = @"
                    IF OBJECT_ID('Users', 'U') IS NULL
                    CREATE TABLE Users (
                        UserId INT IDENTITY(1,1) PRIMARY KEY,
                        FullName NVARCHAR(100) NOT NULL,
                        Email NVARCHAR(150) NOT NULL UNIQUE,
                        Phone NVARCHAR(30) NULL,
                        PasswordHash NVARCHAR(255) NOT NULL,
                        LoyaltyPoints INT NOT NULL DEFAULT 0,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );

                    IF OBJECT_ID('MenuItems', 'U') IS NULL
                    CREATE TABLE MenuItems (
                        MenuItemId INT IDENTITY(1,1) PRIMARY KEY,
                        Name NVARCHAR(100) NOT NULL,
                        Category NVARCHAR(50) NOT NULL,
                        Badge NVARCHAR(40) NULL,
                        DietaryTag NVARCHAR(50) NOT NULL,
                        Description NVARCHAR(300) NOT NULL,
                        Price DECIMAL(10, 2) NOT NULL,
                        IsAvailable BIT NOT NULL DEFAULT 1
                    );

                    IF OBJECT_ID('Orders', 'U') IS NULL
                    CREATE TABLE Orders (
                        OrderId INT IDENTITY(1,1) PRIMARY KEY,
                        OrderNumber NVARCHAR(30) NOT NULL UNIQUE,
                        UserId INT NULL FOREIGN KEY REFERENCES Users(UserId),
                        CustomerName NVARCHAR(100) NOT NULL,
                        TotalAmount DECIMAL(10, 2) NOT NULL,
                        PaymentCategory NVARCHAR(20) NOT NULL,
                        PaymentMethod NVARCHAR(50) NOT NULL,
                        PaymentReference NVARCHAR(100) NULL,
                        OrderType NVARCHAR(30) NOT NULL,
                        CustomerNotes NVARCHAR(255) NULL,
                        PaymentStatus NVARCHAR(40) NOT NULL,
                        OrderStatus NVARCHAR(30) NOT NULL DEFAULT 'Preparing',
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
                    );

                    IF OBJECT_ID('OrderItems', 'U') IS NULL
                    CREATE TABLE OrderItems (
                        OrderItemId INT IDENTITY(1,1) PRIMARY KEY,
                        OrderId INT NOT NULL FOREIGN KEY REFERENCES Orders(OrderId) ON DELETE CASCADE,
                        MenuItemId INT NOT NULL FOREIGN KEY REFERENCES MenuItems(MenuItemId),
                        ItemName NVARCHAR(100) NOT NULL,
                        UnitPrice DECIMAL(10, 2) NOT NULL,
                        Quantity INT NOT NULL
                    );";

                    using (var tblCmd = new SqlCommand(initTables, conn))
                    {
                        tblCmd.ExecuteNonQuery();
                    }

                    using (var checkUser = new SqlCommand("SELECT COUNT(*) FROM Users", conn))
                    {
                        if ((int)checkUser.ExecuteScalar()! == 0)
                        {
                            using var seedUser = new SqlCommand(
                                "INSERT INTO Users (FullName, Email, Phone, PasswordHash, LoyaltyPoints) VALUES (@n, @e, @p, @h, 50)", conn);
                            seedUser.Parameters.AddWithValue("@n", "CafeBrew Member");
                            seedUser.Parameters.AddWithValue("@e", "admin@cafebrew.ph");
                            seedUser.Parameters.AddWithValue("@p", "0917-555-0199");
                            seedUser.Parameters.AddWithValue("@h", HashPassword("Cafe1234"));
                            seedUser.ExecuteNonQuery();
                        }
                    }

                    using (var checkMenu = new SqlCommand("SELECT COUNT(*) FROM MenuItems", conn))
                    {
                        if ((int)checkMenu.ExecuteScalar()! == 0)
                        {
                            string seedSql = @"
                            INSERT INTO MenuItems (Name, Category, Badge, DietaryTag, Description, Price) VALUES
                            ('Whisker Velvet Latte', 'Coffee', 'HOUSE FAVORITE', 'Made to order', 'Rich double shot house espresso topped with silky steamed milk and hand-poured foam art.', 205.00),
                            ('Oat Milk Cortado', 'Coffee', NULL, 'Plant-based', 'Equal parts bold espresso and velvety steamed oat milk for a smooth, balanced finish.', 185.00),
                            ('Decaf Caramel Macc', 'Coffee', 'POPULAR', 'Decaf available', 'Swiss water decaf espresso layered with vanilla steamed milk and house caramel drizzle.', 215.00),
                            ('Iced Matcha Oat Latte', 'Beverages', 'POPULAR', 'Plant-based', 'Ceremonial Uji matcha whisked to order over creamy oat milk and crystal ice.', 195.00),
                            ('Hibiscus Berry Cold Brew', 'Beverages', NULL, 'Made to order', 'Slow-steeped botanical hibiscus tea shaken with wild berry reduction and citrus zest.', 175.00),
                            ('Smoked Salmon Brioche', 'Food', 'HOUSE FAVORITE', 'Made to order', 'Toasted butter brioche layered with herbed cream cheese, cured salmon, and capers.', 265.00),
                            ('Truffle Mushroom Panini', 'Food', NULL, 'Plant-based', 'Roasted wild mushrooms, caramelized onions, and truffle oil pressed in artisan sourdough.', 245.00),
                            ('Burnt Basque Cheesecake', 'Desserts', 'POPULAR', 'Freshly baked', 'Creamy caramelized-top cheesecake served with warm espresso-infused berry compote.', 190.00),
                            ('Brown Butter Cinnamon Roll', 'Desserts', 'HOUSE FAVORITE', 'Freshly baked', 'Soft brioche spiral swirled with Ceylon cinnamon and topped with vanilla bean glaze.', 155.00);";
                            using var seedMenuCmd = new SqlCommand(seedSql, conn);
                            seedMenuCmd.ExecuteNonQuery();
                        }
                    }

                    IsConnected = true;
                    LastError = string.Empty;
                    return;
                }
                catch (Exception ex)
                {
                    IsConnected = false;
                    LastError = ex.Message;
                }
            }
        }

        public CustomerAccount? AuthenticateUser(string emailOrName, string password)
        {
            if (!IsConnected) EnsureDatabaseReady();

            string input = emailOrName.Trim();
            string hash = HashPassword(password);

            if (IsConnected)
            {
                try
                {
                    using var conn = new SqlConnection(BuildConnectionString("CafeBrewDB"));
                    conn.Open();

                    using var cmd = new SqlCommand(
                        "SELECT UserId, FullName, Email, Phone, CreatedAt, LoyaltyPoints FROM Users WHERE (Email = @u OR FullName = @u) AND PasswordHash = @h", conn);
                    cmd.Parameters.AddWithValue("@u", input);
                    cmd.Parameters.AddWithValue("@h", hash);

                    using var reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        return new CustomerAccount(
                            userId: reader.GetInt32(0),
                            fullName: reader.GetString(1),
                            email: reader.GetString(2),
                            phone: reader.IsDBNull(3) ? null : reader.GetString(3),
                            createdAt: reader.GetDateTime(4),
                            loyaltyPoints: reader.GetInt32(5));
                    }
                    return null;
                }
                catch
                {
                    IsConnected = false;
                }
            }

            var local = _offlineUsers.FirstOrDefault(u =>
                (u.Email.Equals(input, StringComparison.OrdinalIgnoreCase) ||
                 u.FullName.Equals(input, StringComparison.OrdinalIgnoreCase)) &&
                u.PasswordHash == hash);

            return local.Id > 0
                ? new CustomerAccount(local.Id, local.FullName, local.Email, local.Phone, local.CreatedAt, 50)
                : null;
        }

        public (bool Success, string Message, CustomerAccount? User) RegisterUser(string fullName, string email, string? phone, string password)
        {
            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new SqlConnection(BuildConnectionString("CafeBrewDB"));
                    conn.Open();

                    using (var existsCmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Email = @e", conn))
                    {
                        existsCmd.Parameters.AddWithValue("@e", email.Trim());
                        if ((int)existsCmd.ExecuteScalar()! > 0)
                            return (false, "An account with that email already exists.", null);
                    }

                    using var insertCmd = new SqlCommand(
                        @"INSERT INTO Users (FullName, Email, Phone, PasswordHash)
                          OUTPUT INSERTED.UserId, INSERTED.CreatedAt
                          VALUES (@n, @e, @p, @h);", conn);
                    insertCmd.Parameters.AddWithValue("@n", fullName.Trim());
                    insertCmd.Parameters.AddWithValue("@e", email.Trim());
                    insertCmd.Parameters.AddWithValue("@p", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone.Trim());
                    insertCmd.Parameters.AddWithValue("@h", HashPassword(password));

                    using var reader = insertCmd.ExecuteReader();
                    if (reader.Read())
                    {
                        var account = new CustomerAccount(
                            userId: reader.GetInt32(0),
                            fullName: fullName.Trim(),
                            email: email.Trim(),
                            phone: phone?.Trim(),
                            createdAt: reader.GetDateTime(1));
                        return (true, "Account created successfully!", account);
                    }
                    return (false, "Unable to create account.", null);
                }
                catch (Exception ex)
                {
                    return (false, "Database error: " + ex.Message, null);
                }
            }

            if (_offlineUsers.Any(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase)))
                return (false, "An account with that email already exists.", null);

            int newId = _offlineUsers.Count + 1;
            var created = DateTime.Now;
            _offlineUsers.Add((newId, fullName.Trim(), email.Trim(), phone?.Trim(), HashPassword(password), created));
            return (true, "Account created in local session mode.", new CustomerAccount(newId, fullName.Trim(), email.Trim(), phone?.Trim(), created));
        }

        public List<MenuItemBase> GetMenuItems()
        {
            var list = new List<MenuItemBase>();
            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new SqlConnection(BuildConnectionString("CafeBrewDB"));
                    conn.Open();

                    using var cmd = new SqlCommand(
                        "SELECT MenuItemId, Name, Category, Badge, DietaryTag, Description, Price, IsAvailable FROM MenuItems WHERE IsAvailable = 1 ORDER BY MenuItemId", conn);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        list.Add(MenuItemBase.CreateFromRecord(
                            id: reader.GetInt32(0),
                            name: reader.GetString(1),
                            category: reader.GetString(2),
                            badge: reader.IsDBNull(3) ? null : reader.GetString(3),
                            dietaryTag: reader.GetString(4),
                            description: reader.GetString(5),
                            price: reader.GetDecimal(6),
                            isAvailable: reader.GetBoolean(7)));
                    }
                }
                catch
                {
                    list = GetFallbackMenuItems();
                }
            }

            return list.Count > 0 ? list : GetFallbackMenuItems();
        }

        public (bool Success, string Message) SaveOrder(OrderRecord order)
        {
            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new SqlConnection(BuildConnectionString("CafeBrewDB"));
                    conn.Open();
                    using var tx = conn.BeginTransaction();

                    string insertOrderSql = @"
                        INSERT INTO Orders (OrderNumber, UserId, CustomerName, TotalAmount, PaymentCategory, PaymentMethod, PaymentReference, OrderType, CustomerNotes, PaymentStatus, OrderStatus)
                        OUTPUT INSERTED.OrderId
                        VALUES (@num, @uid, @cname, @total, @pcat, @pmeth, @pref, @otype, @notes, @pstat, @ostat);";

                    int orderId;
                    using (var cmd = new SqlCommand(insertOrderSql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@num", order.OrderNumber);
                        cmd.Parameters.AddWithValue("@uid", order.UserId.HasValue ? order.UserId.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@cname", order.CustomerName);
                        cmd.Parameters.AddWithValue("@total", order.TotalAmount);
                        cmd.Parameters.AddWithValue("@pcat", order.PaymentCategory);
                        cmd.Parameters.AddWithValue("@pmeth", order.PaymentMethod);
                        cmd.Parameters.AddWithValue("@pref", string.IsNullOrWhiteSpace(order.PaymentReference) ? DBNull.Value : order.PaymentReference);
                        cmd.Parameters.AddWithValue("@otype", order.OrderType);
                        cmd.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(order.CustomerNotes) ? DBNull.Value : order.CustomerNotes);
                        cmd.Parameters.AddWithValue("@pstat", order.PaymentStatus);
                        cmd.Parameters.AddWithValue("@ostat", order.OrderStatus);

                        orderId = (int)cmd.ExecuteScalar()!;
                    }

                    foreach (var item in order.Items)
                    {
                        using var itemCmd = new SqlCommand(
                            @"INSERT INTO OrderItems (OrderId, MenuItemId, ItemName, UnitPrice, Quantity)
                              VALUES (@oid, @mid, @iname, @price, @qty);", conn, tx);
                        itemCmd.Parameters.AddWithValue("@oid", orderId);
                        itemCmd.Parameters.AddWithValue("@mid", item.MenuItemId);
                        itemCmd.Parameters.AddWithValue("@iname", item.ItemName);
                        itemCmd.Parameters.AddWithValue("@price", item.UnitPrice);
                        itemCmd.Parameters.AddWithValue("@qty", item.Quantity);
                        itemCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return (true, "Order saved to SQL Server.");
                }
                catch (Exception ex)
                {
                    _offlineOrders.Insert(0, order);
                    return (false, "Saved locally (SQL Server unavailable: " + ex.Message + ")");
                }
            }

            _offlineOrders.Insert(0, order);
            return (false, "Saved in local session mode (SQL Server LocalDB not running).");
        }

        public List<OrderRecord> GetOrdersForUser(int? userId)
        {
            var orders = new List<OrderRecord>();
            if (IsConnected)
            {
                try
                {
                    using var conn = new SqlConnection(BuildConnectionString("CafeBrewDB"));
                    conn.Open();

                    string sql = userId.HasValue
                        ? "SELECT OrderId, OrderNumber, CustomerName, TotalAmount, PaymentCategory, PaymentMethod, PaymentReference, OrderType, PaymentStatus, OrderStatus, CreatedAt FROM Orders WHERE UserId = @uid ORDER BY CreatedAt DESC"
                        : "SELECT TOP 20 OrderId, OrderNumber, CustomerName, TotalAmount, PaymentCategory, PaymentMethod, PaymentReference, OrderType, PaymentStatus, OrderStatus, CreatedAt FROM Orders ORDER BY CreatedAt DESC";

                    using var cmd = new SqlCommand(sql, conn);
                    if (userId.HasValue) cmd.Parameters.AddWithValue("@uid", userId.Value);

                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        orders.Add(new OrderRecord
                        {
                            OrderId = reader.GetInt32(0),
                            OrderNumber = reader.GetString(1),
                            CustomerName = reader.GetString(2),
                            TotalAmount = reader.GetDecimal(3),
                            PaymentCategory = reader.GetString(4),
                            PaymentMethod = reader.GetString(5),
                            PaymentReference = reader.IsDBNull(6) ? "" : reader.GetString(6),
                            OrderType = reader.GetString(7),
                            PaymentStatus = reader.GetString(8),
                            OrderStatus = reader.GetString(9),
                            CreatedAt = reader.GetDateTime(10)
                        });
                    }
                    return orders;
                }
                catch { }
            }

            return userId.HasValue
                ? _offlineOrders.Where(o => o.UserId == userId).ToList()
                : _offlineOrders.ToList();
        }

        private static List<MenuItemBase> GetFallbackMenuItems() => new()
        {
            MenuItemBase.CreateFromRecord(1, "Whisker Velvet Latte", "Coffee", "HOUSE FAVORITE", "Made to order", "Rich double shot house espresso topped with silky steamed milk and hand-poured foam art.", 205.00m, true),
            MenuItemBase.CreateFromRecord(2, "Oat Milk Cortado", "Coffee", null, "Plant-based", "Equal parts bold espresso and velvety steamed oat milk for a smooth, balanced finish.", 185.00m, true),
            MenuItemBase.CreateFromRecord(3, "Decaf Caramel Macc", "Coffee", "POPULAR", "Decaf available", "Swiss water decaf espresso layered with vanilla steamed milk and house caramel drizzle.", 215.00m, true),
            MenuItemBase.CreateFromRecord(4, "Iced Matcha Oat Latte", "Beverages", "POPULAR", "Plant-based", "Ceremonial Uji matcha whisked to order over creamy oat milk and crystal ice.", 195.00m, true),
            MenuItemBase.CreateFromRecord(5, "Hibiscus Berry Cold Brew", "Beverages", null, "Made to order", "Slow-steeped botanical hibiscus tea shaken with wild berry reduction and citrus zest.", 175.00m, true),
            MenuItemBase.CreateFromRecord(6, "Smoked Salmon Brioche", "Food", "HOUSE FAVORITE", "Made to order", "Toasted butter brioche layered with herbed cream cheese, cured salmon, and capers.", 265.00m, true),
            MenuItemBase.CreateFromRecord(7, "Truffle Mushroom Panini", "Food", null, "Plant-based", "Roasted wild mushrooms, caramelized onions, and truffle oil pressed in artisan sourdough.", 245.00m, true),
            MenuItemBase.CreateFromRecord(8, "Burnt Basque Cheesecake", "Desserts", "POPULAR", "Freshly baked", "Creamy caramelized-top cheesecake served with warm espresso-infused berry compote.", 190.00m, true),
            MenuItemBase.CreateFromRecord(9, "Brown Butter Cinnamon Roll", "Desserts", "HOUSE FAVORITE", "Freshly baked", "Soft brioche spiral swirled with Ceylon cinnamon and topped with vanilla bean glaze.", 155.00m, true)
        };
    }
}
