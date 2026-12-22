using System.Security.Cryptography;
using System.Text;
using CafeApplication.Models;
using Microsoft.Data.Sqlite;

namespace CafeApplication.Data
{
    public class SqliteCafeRepository : ICafeRepository
    {
        private readonly string _connectionString;
        private int _nextOfflineOrderId = 1;
        private readonly List<OrderRecord> _offlineOrders = [];
        private readonly Dictionary<int, int> _offlineLoyaltyPoints = [];
        private readonly List<MenuItemBase> _offlineMenuItems = CreateDefaultMenuItems();
        private readonly List<(int Id, string FullName, string Email, string? Phone, string PasswordHash, string Role, DateTime CreatedAt)> _offlineUsers =
        [
            (1, "CafeBrew Admin", "admin@cafebrew.ph", "0917-555-0199", HashPassword("Cafe1234"), "Admin", DateTime.Now),
            (2, "CafeBrew Member", "customer@cafebrew.ph", "0917-555-0142", HashPassword("Cafe1234"), "Customer", DateTime.Now)
        ];

        public bool IsConnected { get; private set; }
        public string LastError { get; private set; } = string.Empty;
        public string DatabasePath { get; }

        public SqliteCafeRepository()
        {
            string appDataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CafeApplication");
            DatabasePath = Path.Combine(appDataDirectory, "CafeBrew.db");
            _connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true
            }.ToString();
        }

        private SqliteConnection OpenConnection()
        {
            var connection = new SqliteConnection(_connectionString);
            connection.Open();
            return connection;
        }

        private static string HashPassword(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes("CafeBrewSalt2026::" + password));
            return Convert.ToHexString(bytes);
        }

        private static void AddParameter(SqliteCommand command, string name, object? value) =>
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);

        public void EnsureDatabaseReady()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
                using var connection = OpenConnection();
                string[] tableStatements =
                [
                    @"CREATE TABLE IF NOT EXISTS `Users` (
                        `UserId` INTEGER PRIMARY KEY AUTOINCREMENT,
                        `FullName` TEXT NOT NULL,
                        `Email` TEXT NOT NULL COLLATE NOCASE UNIQUE,
                        `Phone` TEXT NULL,
                        `PasswordHash` TEXT NOT NULL,
                        `Role` TEXT NOT NULL DEFAULT 'Customer',
                        `LoyaltyPoints` INTEGER NOT NULL DEFAULT 0,
                        `CreatedAt` TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );",
                    @"CREATE TABLE IF NOT EXISTS `MenuItems` (
                        `MenuItemId` INTEGER PRIMARY KEY AUTOINCREMENT,
                        `Name` TEXT NOT NULL,
                        `Category` TEXT NOT NULL,
                        `Badge` TEXT NULL,
                        `DietaryTag` TEXT NOT NULL,
                        `Description` TEXT NOT NULL,
                        `Price` TEXT NOT NULL,
                        `IsAvailable` INTEGER NOT NULL DEFAULT 1
                    );",
                    @"CREATE TABLE IF NOT EXISTS `Orders` (
                        `OrderId` INTEGER PRIMARY KEY AUTOINCREMENT,
                        `OrderNumber` TEXT NOT NULL UNIQUE,
                        `UserId` INTEGER NULL,
                        `CustomerName` TEXT NOT NULL,
                        `TotalAmount` TEXT NOT NULL,
                        `PaymentCategory` TEXT NOT NULL,
                        `PaymentMethod` TEXT NOT NULL,
                        `PaymentReference` TEXT NULL,
                        `OrderType` TEXT NOT NULL,
                        `DeliveryAddress` TEXT NULL,
                        `DeliveryFee` TEXT NOT NULL DEFAULT '0',
                        `RewardPointsRedeemed` INTEGER NOT NULL DEFAULT 0,
                        `RewardDiscount` TEXT NOT NULL DEFAULT '0',
                        `CustomerNotes` TEXT NULL,
                        `PaymentStatus` TEXT NOT NULL,
                        `OrderStatus` TEXT NOT NULL DEFAULT 'Preparing',
                        `CreatedAt` TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        FOREIGN KEY (`UserId`) REFERENCES `Users`(`UserId`) ON DELETE SET NULL
                    );",
                    @"CREATE TABLE IF NOT EXISTS `OrderItems` (
                        `OrderItemId` INTEGER PRIMARY KEY AUTOINCREMENT,
                        `OrderId` INTEGER NOT NULL,
                        `MenuItemId` INTEGER NULL,
                        `ItemName` TEXT NOT NULL,
                        `UnitPrice` TEXT NOT NULL,
                        `Quantity` INTEGER NOT NULL,
                        FOREIGN KEY (`OrderId`) REFERENCES `Orders`(`OrderId`) ON DELETE CASCADE,
                        FOREIGN KEY (`MenuItemId`) REFERENCES `MenuItems`(`MenuItemId`) ON DELETE SET NULL
                    );"
                ];

                foreach (string sql in tableStatements)
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = sql;
                    command.ExecuteNonQuery();
                }

                EnsureUserRoleColumn(connection);
                EnsureOrderColumns(connection);
                SeedDefaultUsers(connection);
                SeedDefaultMenuItems(connection);

                IsConnected = true;
                LastError = string.Empty;
            }
            catch (Exception ex)
            {
                IsConnected = false;
                LastError = ex.Message;
            }
        }

        private static void EnsureUserRoleColumn(SqliteConnection connection)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info(`Users`);";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetString(1).Equals("Role", StringComparison.OrdinalIgnoreCase))
                    return;
            }
            reader.Close();

            using var alterCommand = connection.CreateCommand();
            alterCommand.CommandText = "ALTER TABLE `Users` ADD COLUMN `Role` TEXT NOT NULL DEFAULT 'Customer';";
            alterCommand.ExecuteNonQuery();
        }

        private static void EnsureOrderColumns(SqliteConnection connection)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info(`Orders`);";
            HashSet<string> columns = new(StringComparer.OrdinalIgnoreCase);
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                    columns.Add(reader.GetString(1));
            }

            string[] migrations =
            [
                "ALTER TABLE `Orders` ADD COLUMN `DeliveryAddress` TEXT NULL",
                "ALTER TABLE `Orders` ADD COLUMN `DeliveryFee` TEXT NOT NULL DEFAULT '0'",
                "ALTER TABLE `Orders` ADD COLUMN `RewardPointsRedeemed` INTEGER NOT NULL DEFAULT 0",
                "ALTER TABLE `Orders` ADD COLUMN `RewardDiscount` TEXT NOT NULL DEFAULT '0'"
            ];
            foreach (var migration in migrations)
            {
                string columnName = migration.Contains("DeliveryAddress", StringComparison.Ordinal)
                    ? "DeliveryAddress"
                    : migration.Contains("DeliveryFee", StringComparison.Ordinal)
                        ? "DeliveryFee"
                        : migration.Contains("RewardPointsRedeemed", StringComparison.Ordinal)
                            ? "RewardPointsRedeemed"
                            : "RewardDiscount";
                if (columns.Contains(columnName)) continue;

                using var alterCommand = connection.CreateCommand();
                alterCommand.CommandText = migration + ";";
                alterCommand.ExecuteNonQuery();
            }
        }

        private static void SeedDefaultUsers(SqliteConnection connection)
        {
            using (var promoteAdmin = connection.CreateCommand())
            {
                promoteAdmin.CommandText = @"UPDATE `Users`
                    SET `Role` = 'Admin',
                        `FullName` = CASE WHEN `FullName` = 'CafeBrew Member' THEN 'CafeBrew Admin' ELSE `FullName` END
                    WHERE LOWER(`Email`) = 'admin@cafebrew.ph';";
                promoteAdmin.ExecuteNonQuery();
            }

            SeedUserIfMissing(connection, "CafeBrew Admin", "admin@cafebrew.ph", "0917-555-0199", "Admin", 100);
            SeedUserIfMissing(connection, "CafeBrew Member", "customer@cafebrew.ph", "0917-555-0142", "Customer", 50);
        }

        private static void SeedUserIfMissing(SqliteConnection connection, string name, string email, string phone, string role, int points)
        {
            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO `Users` (`FullName`, `Email`, `Phone`, `PasswordHash`, `Role`, `LoyaltyPoints`)
                SELECT @name, @email, @phone, @hash, @role, @points
                WHERE NOT EXISTS (SELECT 1 FROM `Users` WHERE LOWER(`Email`) = LOWER(@email));";
            AddParameter(command, "@name", name);
            AddParameter(command, "@email", email);
            AddParameter(command, "@phone", phone);
            AddParameter(command, "@hash", HashPassword("Cafe1234"));
            AddParameter(command, "@role", role);
            AddParameter(command, "@points", points);
            command.ExecuteNonQuery();
        }

        private static void SeedDefaultMenuItems(SqliteConnection connection)
        {
            using var countCommand = connection.CreateCommand();
            countCommand.CommandText = "SELECT COUNT(*) FROM `MenuItems`;";
            if (Convert.ToInt32(countCommand.ExecuteScalar()) != 0)
                return;

            string sql = @"INSERT INTO `MenuItems` (`Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`) VALUES
                ('Whisker Velvet Latte', 'Coffee', 'HOUSE FAVORITE', 'Made to order', 'Rich double shot house espresso topped with silky steamed milk and hand-poured foam art.', 205.00),
                ('Oat Milk Cortado', 'Coffee', NULL, 'Plant-based', 'Equal parts bold espresso and velvety steamed oat milk for a smooth, balanced finish.', 185.00),
                ('Decaf Caramel Macc', 'Coffee', 'POPULAR', 'Decaf available', 'Swiss water decaf espresso layered with vanilla steamed milk and house caramel drizzle.', 215.00),
                ('Iced Matcha Oat Latte', 'Beverages', 'POPULAR', 'Plant-based', 'Ceremonial Uji matcha whisked to order over creamy oat milk and crystal ice.', 195.00),
                ('Hibiscus Berry Cold Brew', 'Beverages', NULL, 'Made to order', 'Slow-steeped botanical hibiscus tea shaken with wild berry reduction and citrus zest.', 175.00),
                ('Smoked Salmon Brioche', 'Food', 'HOUSE FAVORITE', 'Made to order', 'Toasted butter brioche layered with herbed cream cheese, cured salmon, and capers.', 265.00),
                ('Truffle Mushroom Panini', 'Food', NULL, 'Plant-based', 'Roasted wild mushrooms, caramelized onions, and truffle oil pressed in artisan sourdough.', 245.00),
                ('Burnt Basque Cheesecake', 'Desserts', 'POPULAR', 'Freshly baked', 'Creamy caramelized-top cheesecake served with warm espresso-infused berry compote.', 190.00),
                ('Brown Butter Cinnamon Roll', 'Desserts', 'HOUSE FAVORITE', 'Freshly baked', 'Soft brioche spiral swirled with Ceylon cinnamon and topped with vanilla bean glaze.', 155.00);";
            using var seedCommand = connection.CreateCommand();
            seedCommand.CommandText = sql;
            seedCommand.ExecuteNonQuery();
        }

        public CafeUserBase? AuthenticateUser(string emailOrName, string password)
        {
            if (!IsConnected) EnsureDatabaseReady();
            string input = emailOrName.Trim();
            string hash = HashPassword(password);

            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = @"SELECT `UserId`, `FullName`, `Email`, `Phone`, `CreatedAt`, `LoyaltyPoints`, `Role`
                        FROM `Users`
                        WHERE (LOWER(`Email`) = LOWER(@user) OR LOWER(`FullName`) = LOWER(@user))
                          AND `PasswordHash` = @hash LIMIT 1;";
                    AddParameter(command, "@user", input);
                    AddParameter(command, "@hash", hash);
                    using var reader = command.ExecuteReader();
                    if (reader.Read())
                    {
                        int id = reader.GetInt32(0);
                        string name = reader.GetString(1);
                        string email = reader.GetString(2);
                        string? phone = reader.IsDBNull(3) ? null : reader.GetString(3);
                        DateTime createdAt = reader.GetDateTime(4);
                        int points = reader.GetInt32(5);
                        string role = reader.IsDBNull(6) ? "Customer" : reader.GetString(6);
                        return role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                            ? new AdminAccount(id, name, email, phone, createdAt, points)
                            : new CustomerAccount(id, name, email, phone, createdAt, points);
                    }
                    return null;
                }
                catch (Exception ex)
                {
                    IsConnected = false;
                    LastError = ex.Message;
                }
            }

            var (offlineId, offlineName, offlineEmail, offlinePhone, _, offlineRole, offlineCreatedAt) = _offlineUsers.FirstOrDefault(u =>
                (u.Email.Equals(input, StringComparison.OrdinalIgnoreCase) || u.FullName.Equals(input, StringComparison.OrdinalIgnoreCase)) &&
                u.PasswordHash == hash);
            if (offlineId <= 0) return null;
            int fallbackPoints = _offlineLoyaltyPoints.TryGetValue(offlineId, out int savedPoints)
                ? savedPoints
                : offlineRole.Equals("Admin", StringComparison.OrdinalIgnoreCase) ? 100 : 50;
            _offlineLoyaltyPoints[offlineId] = fallbackPoints;
            return offlineRole.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                ? new AdminAccount(offlineId, offlineName, offlineEmail, offlinePhone, offlineCreatedAt, fallbackPoints)
                : new CustomerAccount(offlineId, offlineName, offlineEmail, offlinePhone, offlineCreatedAt, fallbackPoints);
        }

        public (bool Success, string Message, CustomerAccount? User) RegisterUser(string fullName, string email, string? phone, string password)
        {
            if (!IsConnected) EnsureDatabaseReady();
            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = @"INSERT INTO `Users` (`FullName`, `Email`, `Phone`, `PasswordHash`, `Role`)
                        VALUES (@name, @email, @phone, @hash, 'Customer');";
                    AddParameter(command, "@name", fullName.Trim());
                    AddParameter(command, "@email", email.Trim());
                    AddParameter(command, "@phone", string.IsNullOrWhiteSpace(phone) ? null : phone.Trim());
                    AddParameter(command, "@hash", HashPassword(password));
                    command.ExecuteNonQuery();
                    using var idCommand = connection.CreateCommand();
                    idCommand.CommandText = "SELECT last_insert_rowid();";
                    int newId = Convert.ToInt32(idCommand.ExecuteScalar());
                    var account = new CustomerAccount(newId, fullName.Trim(), email.Trim(), phone?.Trim(), DateTime.Now);
                    return (true, "Account created successfully!", account);
                }
                catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
                {
                    return (false, "An account with that email already exists.", null);
                }
                catch (Exception ex)
                {
                    return (false, "SQLite error: " + ex.Message, null);
                }
            }

            if (_offlineUsers.Any(u => u.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase)))
                return (false, "An account with that email already exists.", null);
            int id = _offlineUsers.Count + 1;
            DateTime created = DateTime.Now;
            _offlineUsers.Add((id, fullName.Trim(), email.Trim(), phone?.Trim(), HashPassword(password), "Customer", created));
            _offlineLoyaltyPoints[id] = 0;
            return (true, "Account created in local session mode.", new CustomerAccount(id, fullName.Trim(), email.Trim(), phone?.Trim(), created));
        }

        public List<MenuItemBase> GetMenuItems(bool includeUnavailable = false)
        {
            if (!IsConnected) EnsureDatabaseReady();
            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = includeUnavailable
                        ? "SELECT `MenuItemId`, `Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`, `IsAvailable` FROM `MenuItems` ORDER BY `MenuItemId`;"
                        : "SELECT `MenuItemId`, `Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`, `IsAvailable` FROM `MenuItems` WHERE `IsAvailable` = 1 ORDER BY `MenuItemId`;";
                    using var reader = command.ExecuteReader();
                    List<MenuItemBase> items = [];
                    while (reader.Read())
                    {
                        items.Add(MenuItemBase.CreateFromRecord(
                            reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                            reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetString(4),
                            reader.GetString(5), reader.GetDecimal(6), Convert.ToBoolean(reader.GetValue(7))));
                    }
                    return items;
                }
                catch (Exception ex) { LastError = ex.Message; }
            }
            return includeUnavailable ? [.. _offlineMenuItems] : [.. _offlineMenuItems.Where(item => item.IsAvailable)];
        }

        public (bool Success, string Message, MenuItemBase? Item) AddMenuItem(string name, string category, string? badge, string dietaryTag, string description, decimal price, bool isAvailable)
        {
            if (string.IsNullOrWhiteSpace(name)) return (false, "Menu item name is required.", null);
            if (price < 0) return (false, "Price cannot be negative.", null);
            string cleanName = name.Trim();
            string cleanCategory = string.IsNullOrWhiteSpace(category) ? "Coffee" : category.Trim();
            string? cleanBadge = string.IsNullOrWhiteSpace(badge) || badge == "(None)" ? null : badge.Trim().ToUpperInvariant();
            string cleanDietary = string.IsNullOrWhiteSpace(dietaryTag) ? "Made to order" : dietaryTag.Trim();
            string cleanDescription = string.IsNullOrWhiteSpace(description) ? "Freshly prepared by CafeBrew." : description.Trim();
            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = @"INSERT INTO `MenuItems` (`Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`, `IsAvailable`)
                        VALUES (@name, @category, @badge, @dietary, @description, @price, @available);";
                    AddParameter(command, "@name", cleanName);
                    AddParameter(command, "@category", cleanCategory);
                    AddParameter(command, "@badge", cleanBadge);
                    AddParameter(command, "@dietary", cleanDietary);
                    AddParameter(command, "@description", cleanDescription);
                    AddParameter(command, "@price", price);
                    AddParameter(command, "@available", isAvailable ? 1 : 0);
                    command.ExecuteNonQuery();
                    using var idCommand = connection.CreateCommand();
                    idCommand.CommandText = "SELECT last_insert_rowid();";
                    int id = Convert.ToInt32(idCommand.ExecuteScalar());
                    var item = MenuItemBase.CreateFromRecord(id, cleanName, cleanCategory, cleanBadge, cleanDietary, cleanDescription, price, isAvailable);
                    return (true, $"Added '{cleanName}' to SQLite database.", item);
                }
                catch (Exception ex) { return (false, "SQLite error adding menu item: " + ex.Message, null); }
            }

            int offlineId = _offlineMenuItems.Count == 0 ? 1 : _offlineMenuItems.Max(item => item.MenuItemId) + 1;
            var offlineItem = MenuItemBase.CreateFromRecord(offlineId, cleanName, cleanCategory, cleanBadge, cleanDietary, cleanDescription, price, isAvailable);
            _offlineMenuItems.Add(offlineItem);
            return (true, $"Added '{cleanName}' in local session mode.", offlineItem);
        }

        public (bool Success, string Message) UpdateMenuItem(int menuItemId, string name, string category, string? badge, string dietaryTag, string description, decimal price, bool isAvailable)
        {
            if (menuItemId <= 0) return (false, "Select a valid menu item to update.");
            if (string.IsNullOrWhiteSpace(name)) return (false, "Menu item name is required.");
            if (price < 0) return (false, "Price cannot be negative.");
            string cleanName = name.Trim();
            string cleanCategory = string.IsNullOrWhiteSpace(category) ? "Coffee" : category.Trim();
            string? cleanBadge = string.IsNullOrWhiteSpace(badge) || badge == "(None)" ? null : badge.Trim().ToUpperInvariant();
            string cleanDietary = string.IsNullOrWhiteSpace(dietaryTag) ? "Made to order" : dietaryTag.Trim();
            string cleanDescription = string.IsNullOrWhiteSpace(description) ? "Freshly prepared by CafeBrew." : description.Trim();
            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = @"UPDATE `MenuItems` SET `Name` = @name, `Category` = @category, `Badge` = @badge,
                        `DietaryTag` = @dietary, `Description` = @description, `Price` = @price, `IsAvailable` = @available
                        WHERE `MenuItemId` = @id;";
                    AddParameter(command, "@id", menuItemId);
                    AddParameter(command, "@name", cleanName);
                    AddParameter(command, "@category", cleanCategory);
                    AddParameter(command, "@badge", cleanBadge);
                    AddParameter(command, "@dietary", cleanDietary);
                    AddParameter(command, "@description", cleanDescription);
                    AddParameter(command, "@price", price);
                    AddParameter(command, "@available", isAvailable ? 1 : 0);
                    return command.ExecuteNonQuery() > 0
                        ? (true, $"Updated '{cleanName}' in SQLite database.")
                        : (false, "Menu item was not found in database.");
                }
                catch (Exception ex) { return (false, "SQLite error updating menu item: " + ex.Message); }
            }
            int index = _offlineMenuItems.FindIndex(item => item.MenuItemId == menuItemId);
            if (index < 0) return (false, "Menu item not found.");
            _offlineMenuItems[index] = MenuItemBase.CreateFromRecord(menuItemId, cleanName, cleanCategory, cleanBadge, cleanDietary, cleanDescription, price, isAvailable);
            return (true, $"Updated '{cleanName}' in local session mode.");
        }

        public (bool Success, string Message) DeleteMenuItem(int menuItemId)
        {
            if (menuItemId <= 0) return (false, "Select a valid menu item to delete.");
            if (!IsConnected) EnsureDatabaseReady();
            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = "DELETE FROM `MenuItems` WHERE `MenuItemId` = @id;";
                    AddParameter(command, "@id", menuItemId);
                    return command.ExecuteNonQuery() > 0
                        ? (true, "Menu item permanently deleted from SQLite database.")
                        : (false, "Menu item was not found in database.");
                }
                catch (Exception ex) { return (false, "SQLite error deleting menu item: " + ex.Message); }
            }
            return _offlineMenuItems.RemoveAll(item => item.MenuItemId == menuItemId) > 0
                ? (true, "Menu item deleted in local session mode.")
                : (false, "Menu item not found.");
        }

        public (bool Success, string Message) SaveOrder(OrderRecord order)
        {
            if (!IsConnected) EnsureDatabaseReady();
            order.ItemsSummary = string.Join(", ", order.Items.Select(item => $"{item.Quantity}x {item.ItemName}"));
            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var transaction = connection.BeginTransaction();
                    using (var command = connection.CreateCommand())
                    {
                        command.Transaction = transaction;
                        command.CommandText = @"INSERT INTO `Orders` (`OrderNumber`, `UserId`, `CustomerName`, `TotalAmount`, `PaymentCategory`, `PaymentMethod`, `PaymentReference`, `OrderType`, `DeliveryAddress`, `DeliveryFee`, `RewardPointsRedeemed`, `RewardDiscount`, `CustomerNotes`, `PaymentStatus`, `OrderStatus`)
                            VALUES (@number, @userId, @customer, @total, @category, @method, @reference, @type, @deliveryAddress, @deliveryFee, @rewardPoints, @rewardDiscount, @notes, @paymentStatus, @orderStatus);";
                        AddParameter(command, "@number", order.OrderNumber);
                        AddParameter(command, "@userId", order.UserId);
                        AddParameter(command, "@customer", order.CustomerName);
                        AddParameter(command, "@total", order.TotalAmount);
                        AddParameter(command, "@category", order.PaymentCategory);
                        AddParameter(command, "@method", order.PaymentMethod);
                        AddParameter(command, "@reference", string.IsNullOrWhiteSpace(order.PaymentReference) ? null : order.PaymentReference);
                        AddParameter(command, "@type", order.OrderType);
                        AddParameter(command, "@deliveryAddress", string.IsNullOrWhiteSpace(order.DeliveryAddress) ? null : order.DeliveryAddress);
                        AddParameter(command, "@deliveryFee", order.DeliveryFee);
                        AddParameter(command, "@rewardPoints", order.RewardPointsRedeemed);
                        AddParameter(command, "@rewardDiscount", order.RewardDiscount);
                        AddParameter(command, "@notes", string.IsNullOrWhiteSpace(order.CustomerNotes) ? null : order.CustomerNotes);
                        AddParameter(command, "@paymentStatus", order.PaymentStatus);
                        AddParameter(command, "@orderStatus", order.OrderStatus);
                        command.ExecuteNonQuery();
                    }
                    using (var idCommand = connection.CreateCommand())
                    {
                        idCommand.Transaction = transaction;
                        idCommand.CommandText = "SELECT last_insert_rowid();";
                        order.OrderId = Convert.ToInt32(idCommand.ExecuteScalar());
                    }
                    foreach (var item in order.Items)
                    {
                        using var itemCommand = connection.CreateCommand();
                        itemCommand.Transaction = transaction;
                        itemCommand.CommandText = @"INSERT INTO `OrderItems` (`OrderId`, `MenuItemId`, `ItemName`, `UnitPrice`, `Quantity`)
                            VALUES (@orderId, @menuItemId, @name, @price, @quantity);";
                        AddParameter(itemCommand, "@orderId", order.OrderId);
                        AddParameter(itemCommand, "@menuItemId", item.MenuItemId > 0 ? item.MenuItemId : null);
                        AddParameter(itemCommand, "@name", item.ItemName);
                        AddParameter(itemCommand, "@price", item.UnitPrice);
                        AddParameter(itemCommand, "@quantity", item.Quantity);
                        itemCommand.ExecuteNonQuery();
                    }
                    transaction.Commit();
                    return (true, "Order saved to SQLite database.");
                }
                catch (Exception ex)
                {
                    order.OrderId = _nextOfflineOrderId++;
                    _offlineOrders.Insert(0, order);
                    return (false, "Saved locally (SQLite unavailable: " + ex.Message + ")");
                }
            }
            order.OrderId = _nextOfflineOrderId++;
            _offlineOrders.Insert(0, order);
            return (false, "Saved in local session mode (SQLite database unavailable).");
        }

        public List<OrderRecord> GetOrdersForUser(int? userId)
        {
            List<OrderRecord> orders = GetAllOrders();
            return userId.HasValue ? [.. orders.Where(order => order.UserId == userId.Value)] : [.. orders.Take(20)];
        }

        public List<OrderRecord> GetAllOrders()
        {
            if (!IsConnected) EnsureDatabaseReady();
            List<OrderRecord> orders = [];
            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = @"SELECT `OrderId`, `OrderNumber`, `UserId`, `CustomerName`, `TotalAmount`, `PaymentCategory`, `PaymentMethod`, `PaymentReference`,
                            `OrderType`, `DeliveryAddress`, `DeliveryFee`, `RewardPointsRedeemed`, `RewardDiscount`, `CustomerNotes`, `PaymentStatus`, `OrderStatus`, `CreatedAt`
                            FROM `Orders` ORDER BY `CreatedAt` DESC, `OrderId` DESC;";
                        using var reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            orders.Add(new OrderRecord
                            {
                                OrderId = reader.GetInt32(0),
                                OrderNumber = reader.GetString(1),
                                UserId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                                CustomerName = reader.GetString(3),
                                TotalAmount = reader.GetDecimal(4),
                                PaymentCategory = reader.GetString(5),
                                PaymentMethod = reader.GetString(6),
                                PaymentReference = reader.IsDBNull(7) ? "" : reader.GetString(7),
                                OrderType = reader.GetString(8),
                                DeliveryAddress = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                DeliveryFee = reader.GetDecimal(10),
                                RewardPointsRedeemed = reader.GetInt32(11),
                                RewardDiscount = reader.GetDecimal(12),
                                CustomerNotes = reader.IsDBNull(13) ? "" : reader.GetString(13),
                                PaymentStatus = reader.GetString(14),
                                OrderStatus = reader.GetString(15),
                                CreatedAt = reader.GetDateTime(16)
                            });
                        }
                    }

                    Dictionary<int, List<OrderItemRecord>> itemsByOrder = [];
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = "SELECT `OrderId`, `MenuItemId`, `ItemName`, `UnitPrice`, `Quantity` FROM `OrderItems`;";
                        using var reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            int orderId = reader.GetInt32(0);
                            if (!itemsByOrder.TryGetValue(orderId, out var items))
                                itemsByOrder[orderId] = items = [];
                            items.Add(new OrderItemRecord
                            {
                                MenuItemId = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
                                ItemName = reader.GetString(2),
                                UnitPrice = reader.GetDecimal(3),
                                Quantity = reader.GetInt32(4)
                            });
                        }
                    }
                    foreach (var order in orders)
                    {
                        if (itemsByOrder.TryGetValue(order.OrderId, out var items))
                        {
                            order.Items = items;
                            order.ItemsSummary = string.Join(", ", items.Select(item => $"{item.Quantity}x {item.ItemName}"));
                        }
                    }
                    return orders;
                }
                catch (Exception ex) { LastError = ex.Message; }
            }
            return [.. _offlineOrders.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.OrderId)];
        }

        public (bool Success, string Message) UpdateOrderPaymentDetails(int orderId, string paymentCategory, string paymentMethod, string? paymentReference, string paymentStatus)
        {
            if (orderId <= 0) return (false, "Order reference is invalid.");
            if (!IsConnected) EnsureDatabaseReady();
            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = @"UPDATE `Orders` SET `PaymentCategory` = @category, `PaymentMethod` = @method,
                        `PaymentReference` = @reference, `PaymentStatus` = @status WHERE `OrderId` = @id;";
                    AddParameter(command, "@id", orderId);
                    AddParameter(command, "@category", paymentCategory.Trim());
                    AddParameter(command, "@method", paymentMethod.Trim());
                    AddParameter(command, "@reference", string.IsNullOrWhiteSpace(paymentReference) ? null : paymentReference.Trim());
                    AddParameter(command, "@status", paymentStatus.Trim());
                    return command.ExecuteNonQuery() > 0
                        ? (true, $"Payment updated to {paymentCategory} ({paymentMethod}).")
                        : (false, "Order not found in database.");
                }
                catch (Exception ex) { return (false, "SQLite error updating payment: " + ex.Message); }
            }
            var target = _offlineOrders.FirstOrDefault(order => order.OrderId == orderId);
            if (target == null) return (false, "Order not found.");
            target.PaymentCategory = paymentCategory.Trim();
            target.PaymentMethod = paymentMethod.Trim();
            target.PaymentReference = paymentReference?.Trim();
            target.PaymentStatus = paymentStatus.Trim();
            return (true, $"Payment updated to {paymentCategory} ({paymentMethod}) in local session mode.");
        }

        public (bool Success, string Message) UpdateOrderStatus(int orderId, string orderStatus, string paymentStatus)
        {
            if (orderId <= 0) return (false, "Select a valid order to update.");
            string cleanOrderStatus = orderStatus.Trim();
            string cleanPaymentStatus = paymentStatus.Trim();
            if (string.IsNullOrWhiteSpace(cleanOrderStatus)) return (false, "Order status cannot be empty.");
            if (string.IsNullOrWhiteSpace(cleanPaymentStatus)) return (false, "Payment status cannot be empty.");
            if (cleanOrderStatus.Length > 50 || cleanPaymentStatus.Length > 50) return (false, "Status text must be 50 characters or fewer.");
            if (!IsConnected) EnsureDatabaseReady();
            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = "UPDATE `Orders` SET `OrderStatus` = @orderStatus, `PaymentStatus` = @paymentStatus WHERE `OrderId` = @id;";
                    AddParameter(command, "@id", orderId);
                    AddParameter(command, "@orderStatus", cleanOrderStatus);
                    AddParameter(command, "@paymentStatus", cleanPaymentStatus);
                    return command.ExecuteNonQuery() > 0
                        ? (true, $"Updated order status to '{cleanOrderStatus}' and payment to '{cleanPaymentStatus}'.")
                        : (false, "Order was not found in database.");
                }
                catch (Exception ex) { return (false, "SQLite error updating order status: " + ex.Message); }
            }
            var target = _offlineOrders.FirstOrDefault(order => order.OrderId == orderId);
            if (target == null) return (false, "Order not found.");
            target.OrderStatus = cleanOrderStatus;
            target.PaymentStatus = cleanPaymentStatus;
            return (true, $"Updated order status to '{cleanOrderStatus}' and payment to '{cleanPaymentStatus}' in local session mode.");
        }

        public (bool Success, string Message) AdjustLoyaltyPoints(int userId, int pointDelta)
        {
            if (userId <= 0) return (false, "Member account is invalid.");
            if (!IsConnected) EnsureDatabaseReady();
            if (IsConnected)
            {
                try
                {
                    using var connection = OpenConnection();
                    using var command = connection.CreateCommand();
                    command.CommandText = @"UPDATE `Users`
                        SET `LoyaltyPoints` = MAX(0, `LoyaltyPoints` + @delta)
                        WHERE `UserId` = @userId;";
                    AddParameter(command, "@delta", pointDelta);
                    AddParameter(command, "@userId", userId);
                    return command.ExecuteNonQuery() > 0
                        ? (true, "Loyalty points updated.")
                        : (false, "Member account was not found.");
                }
                catch (Exception ex) { return (false, "SQLite error updating loyalty points: " + ex.Message); }
            }

            int current = _offlineLoyaltyPoints.TryGetValue(userId, out int points) ? points : 0;
            _offlineLoyaltyPoints[userId] = Math.Max(0, current + pointDelta);
            return (true, "Loyalty points updated in local session mode.");
        }

        public SalesSummary GetSalesSummary()
        {
            List<OrderRecord> orders = GetAllOrders();
            List<MenuItemBase> menuItems = GetMenuItems(includeUnavailable: true);
            List<OrderRecord> activeOrders = [.. orders.Where(order => !order.OrderStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))];
            DateTime today = DateTime.Today;
            List<OrderRecord> todayOrders = [.. activeOrders.Where(order => order.CreatedAt.Date == today)];
            var topGroup = activeOrders.SelectMany(order => order.Items).GroupBy(item => item.ItemName)
                .Select(group => new { Name = group.Key, Quantity = group.Sum(item => item.Quantity) })
                .OrderByDescending(group => group.Quantity).FirstOrDefault();
            decimal totalRevenue = activeOrders.Sum(order => order.TotalAmount);

            return new SalesSummary
            {
                TotalRevenue = totalRevenue,
                TodayRevenue = todayOrders.Sum(order => order.TotalAmount),
                TotalOrders = orders.Count,
                TodayOrders = todayOrders.Count,
                PreparingOrders = orders.Count(order => !order.OrderStatus.Equals("Completed", StringComparison.OrdinalIgnoreCase) && !order.OrderStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)),
                CompletedOrders = orders.Count(order => order.OrderStatus.Equals("Completed", StringComparison.OrdinalIgnoreCase)),
                CancelledOrders = orders.Count(order => order.OrderStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)),
                AverageOrderValue = activeOrders.Count > 0 ? totalRevenue / activeOrders.Count : 0m,
                OnlineRevenue = activeOrders.Where(order => order.PaymentCategory.Equals("Online", StringComparison.OrdinalIgnoreCase) || order.PaymentCategory.Equals("Cashless", StringComparison.OrdinalIgnoreCase)).Sum(order => order.TotalAmount),
                CashRevenue = activeOrders.Where(order => order.PaymentCategory.Equals("Cash", StringComparison.OrdinalIgnoreCase)).Sum(order => order.TotalAmount),
                TopSellingItem = topGroup == null ? "No sales yet" : $"{topGroup.Name} ({topGroup.Quantity} sold)",
                ActiveMenuItemsCount = menuItems.Count(item => item.IsAvailable),
                TotalMenuItemsCount = menuItems.Count
            };
        }

        private static List<MenuItemBase> CreateDefaultMenuItems() =>
        [
            MenuItemBase.CreateFromRecord(1, "Whisker Velvet Latte", "Coffee", "HOUSE FAVORITE", "Made to order", "Rich double shot house espresso topped with silky steamed milk and hand-poured foam art.", 205.00m, true),
            MenuItemBase.CreateFromRecord(2, "Oat Milk Cortado", "Coffee", null, "Plant-based", "Equal parts bold espresso and velvety steamed oat milk for a smooth, balanced finish.", 185.00m, true),
            MenuItemBase.CreateFromRecord(3, "Decaf Caramel Macc", "Coffee", "POPULAR", "Decaf available", "Swiss water decaf espresso layered with vanilla steamed milk and house caramel drizzle.", 215.00m, true),
            MenuItemBase.CreateFromRecord(4, "Iced Matcha Oat Latte", "Beverages", "POPULAR", "Plant-based", "Ceremonial Uji matcha whisked to order over creamy oat milk and crystal ice.", 195.00m, true),
            MenuItemBase.CreateFromRecord(5, "Hibiscus Berry Cold Brew", "Beverages", null, "Made to order", "Slow-steeped botanical hibiscus tea shaken with wild berry reduction and citrus zest.", 175.00m, true),
            MenuItemBase.CreateFromRecord(6, "Smoked Salmon Brioche", "Food", "HOUSE FAVORITE", "Made to order", "Toasted butter brioche layered with herbed cream cheese, cured salmon, and capers.", 265.00m, true),
            MenuItemBase.CreateFromRecord(7, "Truffle Mushroom Panini", "Food", null, "Plant-based", "Roasted wild mushrooms, caramelized onions, and truffle oil pressed in artisan sourdough.", 245.00m, true),
            MenuItemBase.CreateFromRecord(8, "Burnt Basque Cheesecake", "Desserts", "POPULAR", "Freshly baked", "Creamy caramelized-top cheesecake served with warm espresso-infused berry compote.", 190.00m, true),
            MenuItemBase.CreateFromRecord(9, "Brown Butter Cinnamon Roll", "Desserts", "HOUSE FAVORITE", "Freshly baked", "Soft brioche spiral swirled with Ceylon cinnamon and topped with vanilla bean glaze.", 155.00m, true)
        ];
    }
}
