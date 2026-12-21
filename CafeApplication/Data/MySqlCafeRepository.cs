using System.Security.Cryptography;
using System.Text;
using CafeApplication.Models;
using MySqlConnector;

namespace CafeApplication.Data
{
    public class MySqlCafeRepository : ICafeRepository
    {
        private const string DefaultDatabaseName = "CafeBrewDB";
        private const string DefaultConnectionString =
            "Server=localhost;Port=3306;Database=CafeBrewDB;User ID=root;Password=;AllowPublicKeyRetrieval=True;SslMode=Preferred;Connection Timeout=5;";

        private readonly string _configuredConnectionString;
        private readonly string _databaseName;
        private int _nextOfflineOrderId = 1;
        private readonly List<OrderRecord> _offlineOrders = new();
        private readonly List<MenuItemBase> _offlineMenuItems = CreateDefaultMenuItems();
        private readonly List<(int Id, string FullName, string Email, string? Phone, string PasswordHash, string Role, DateTime CreatedAt)> _offlineUsers = new()
        {
            (1, "CafeBrew Admin", "admin@cafebrew.ph", "0917-555-0199", HashPassword("Cafe1234"), "Admin", DateTime.Now),
            (2, "CafeBrew Member", "customer@cafebrew.ph", "0917-555-0142", HashPassword("Cafe1234"), "Customer", DateTime.Now)
        };

        public bool IsConnected { get; private set; }
        public string LastError { get; private set; } = string.Empty;

        public MySqlCafeRepository()
        {
            _configuredConnectionString = LoadConnectionString();
            try
            {
                var builder = new MySqlConnectionStringBuilder(_configuredConnectionString);
                _databaseName = string.IsNullOrWhiteSpace(builder.Database)
                    ? DefaultDatabaseName
                    : builder.Database.Trim();
            }
            catch
            {
                _databaseName = DefaultDatabaseName;
            }
        }

        private static string LoadConnectionString()
        {
            string[] candidatePaths =
            {
                Path.Combine(AppContext.BaseDirectory, "dbconfig.txt"),
                Path.Combine(Directory.GetCurrentDirectory(), "dbconfig.txt")
            };

            foreach (var configPath in candidatePaths)
            {
                try
                {
                    if (!File.Exists(configPath))
                        continue;

                    string? line = File.ReadAllLines(configPath)
                        .Select(l => l.Trim())
                        .FirstOrDefault(l =>
                            !string.IsNullOrWhiteSpace(l) &&
                            !l.StartsWith('#') &&
                            !l.StartsWith("//", StringComparison.Ordinal));

                    if (!string.IsNullOrWhiteSpace(line))
                        return line;
                }
                catch
                {
                    // Fall through to next candidate or default connection string.
                }
            }

            return DefaultConnectionString;
        }

        private string BuildConnectionString(string? databaseName)
        {
            var builder = new MySqlConnectionStringBuilder(_configuredConnectionString);
            if (databaseName == null)
                builder.Database = string.Empty;
            else
                builder.Database = databaseName;

            if (builder.ConnectionTimeout == 0)
                builder.ConnectionTimeout = 5;

            return builder.ConnectionString;
        }

        private static string EscapeIdentifier(string identifier) =>
            identifier.Replace("`", "``");

        private static string HashPassword(string password)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes("CafeBrewSalt2026::" + password));
            return Convert.ToHexString(bytes);
        }

        public void EnsureDatabaseReady()
        {
            try
            {
                // Step 1: Create the target database if the configured MySQL user has permission.
                try
                {
                    using var serverConn = new MySqlConnection(BuildConnectionString(null));
                    serverConn.Open();
                    string safeDb = EscapeIdentifier(_databaseName);
                    using var createDbCmd = new MySqlCommand(
                        $"CREATE DATABASE IF NOT EXISTS `{safeDb}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;",
                        serverConn);
                    createDbCmd.ExecuteNonQuery();
                }
                catch
                {
                    // Ignore if account only has access to the pre-created database; Step 2 connects directly.
                }

                // Step 2: Connect directly to the target MySQL database.
                using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                conn.Open();

                // Step 3: Initialize tables individually (safe even when multi-statements are restricted).
                string[] tableStatements =
                {
                    @"CREATE TABLE IF NOT EXISTS `Users` (
                        `UserId` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
                        `FullName` VARCHAR(100) NOT NULL,
                        `Email` VARCHAR(150) NOT NULL,
                        `Phone` VARCHAR(30) NULL,
                        `PasswordHash` VARCHAR(255) NOT NULL,
                        `Role` VARCHAR(20) NOT NULL DEFAULT 'Customer',
                        `LoyaltyPoints` INT NOT NULL DEFAULT 0,
                        `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        UNIQUE KEY `UQ_Users_Email` (`Email`)
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;",

                    @"CREATE TABLE IF NOT EXISTS `MenuItems` (
                        `MenuItemId` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
                        `Name` VARCHAR(100) NOT NULL,
                        `Category` VARCHAR(50) NOT NULL,
                        `Badge` VARCHAR(40) NULL,
                        `DietaryTag` VARCHAR(50) NOT NULL,
                        `Description` VARCHAR(300) NOT NULL,
                        `Price` DECIMAL(10, 2) NOT NULL,
                        `IsAvailable` TINYINT(1) NOT NULL DEFAULT 1
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;",

                    @"CREATE TABLE IF NOT EXISTS `Orders` (
                        `OrderId` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
                        `OrderNumber` VARCHAR(30) NOT NULL,
                        `UserId` INT NULL,
                        `CustomerName` VARCHAR(100) NOT NULL,
                        `TotalAmount` DECIMAL(10, 2) NOT NULL,
                        `PaymentCategory` VARCHAR(20) NOT NULL,
                        `PaymentMethod` VARCHAR(50) NOT NULL,
                        `PaymentReference` VARCHAR(100) NULL,
                        `OrderType` VARCHAR(30) NOT NULL,
                        `CustomerNotes` VARCHAR(255) NULL,
                        `PaymentStatus` VARCHAR(50) NOT NULL,
                        `OrderStatus` VARCHAR(50) NOT NULL DEFAULT 'Preparing',
                        `DeliveryAddress` VARCHAR(255) NULL,
                        `DeliveryBranch` VARCHAR(100) NULL,
                        `DeliveryLatitude` DOUBLE NULL,
                        `DeliveryLongitude` DOUBLE NULL,
                        `DeliveryDistanceKm` DECIMAL(6, 2) NULL,
                        `DeliveryFee` DECIMAL(10, 2) NOT NULL DEFAULT 0.00,
                        `EstimatedDeliveryMinutes` INT NULL,
                        `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        UNIQUE KEY `UQ_Orders_OrderNumber` (`OrderNumber`),
                        CONSTRAINT `FK_Orders_Users` FOREIGN KEY (`UserId`) REFERENCES `Users`(`UserId`) ON DELETE SET NULL
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;",

                    @"CREATE TABLE IF NOT EXISTS `OrderItems` (
                        `OrderItemId` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
                        `OrderId` INT NOT NULL,
                        `MenuItemId` INT NULL,
                        `ItemName` VARCHAR(100) NOT NULL,
                        `UnitPrice` DECIMAL(10, 2) NOT NULL,
                        `Quantity` INT NOT NULL,
                        CONSTRAINT `FK_OrderItems_Orders` FOREIGN KEY (`OrderId`) REFERENCES `Orders`(`OrderId`) ON DELETE CASCADE,
                        CONSTRAINT `FK_OrderItems_MenuItems` FOREIGN KEY (`MenuItemId`) REFERENCES `MenuItems`(`MenuItemId`) ON DELETE SET NULL
                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;"
                };

                foreach (var sql in tableStatements)
                {
                    using var tblCmd = new MySqlCommand(sql, conn);
                    tblCmd.ExecuteNonQuery();
                }

                // Step 4: Safe migrations for older imported schemas.
                AddColumnIfMissing(conn, "Users", "Role", "VARCHAR(20) NOT NULL DEFAULT 'Customer'");
                AddColumnIfMissing(conn, "Orders", "DeliveryAddress", "VARCHAR(255) NULL");
                AddColumnIfMissing(conn, "Orders", "DeliveryBranch", "VARCHAR(100) NULL");
                AddColumnIfMissing(conn, "Orders", "DeliveryLatitude", "DOUBLE NULL");
                AddColumnIfMissing(conn, "Orders", "DeliveryLongitude", "DOUBLE NULL");
                AddColumnIfMissing(conn, "Orders", "DeliveryDistanceKm", "DECIMAL(6, 2) NULL");
                AddColumnIfMissing(conn, "Orders", "DeliveryFee", "DECIMAL(10, 2) NOT NULL DEFAULT 0.00");
                AddColumnIfMissing(conn, "Orders", "EstimatedDeliveryMinutes", "INT NULL");
                EnsureOrderItemsMenuItemNullable(conn);
                EnsureOrderStatusColumnsExpanded(conn);

                // Step 5: Seed default accounts and menu items idempotently.
                using (var promoteAdmin = new MySqlCommand(
                    @"UPDATE `Users`
                      SET `Role` = 'Admin',
                          `FullName` = CASE WHEN `FullName` = 'CafeBrew Member' THEN 'CafeBrew Admin' ELSE `FullName` END
                      WHERE LOWER(`Email`) = 'admin@cafebrew.ph';", conn))
                {
                    promoteAdmin.ExecuteNonQuery();
                }

                using (var checkAdmin = new MySqlCommand(
                    "SELECT COUNT(*) FROM `Users` WHERE LOWER(`Email`) = 'admin@cafebrew.ph';", conn))
                {
                    if (Convert.ToInt32(checkAdmin.ExecuteScalar()) == 0)
                    {
                        using var seedAdmin = new MySqlCommand(
                            "INSERT INTO `Users` (`FullName`, `Email`, `Phone`, `PasswordHash`, `Role`, `LoyaltyPoints`) VALUES (@n, @e, @p, @h, 'Admin', 100);",
                            conn);
                        seedAdmin.Parameters.AddWithValue("@n", "CafeBrew Admin");
                        seedAdmin.Parameters.AddWithValue("@e", "admin@cafebrew.ph");
                        seedAdmin.Parameters.AddWithValue("@p", "0917-555-0199");
                        seedAdmin.Parameters.AddWithValue("@h", HashPassword("Cafe1234"));
                        seedAdmin.ExecuteNonQuery();
                    }
                }

                using (var checkCustomer = new MySqlCommand(
                    "SELECT COUNT(*) FROM `Users` WHERE LOWER(`Email`) = 'customer@cafebrew.ph';", conn))
                {
                    if (Convert.ToInt32(checkCustomer.ExecuteScalar()) == 0)
                    {
                        using var seedCustomer = new MySqlCommand(
                            "INSERT INTO `Users` (`FullName`, `Email`, `Phone`, `PasswordHash`, `Role`, `LoyaltyPoints`) VALUES (@n, @e, @p, @h, 'Customer', 50);",
                            conn);
                        seedCustomer.Parameters.AddWithValue("@n", "CafeBrew Member");
                        seedCustomer.Parameters.AddWithValue("@e", "customer@cafebrew.ph");
                        seedCustomer.Parameters.AddWithValue("@p", "0917-555-0142");
                        seedCustomer.Parameters.AddWithValue("@h", HashPassword("Cafe1234"));
                        seedCustomer.ExecuteNonQuery();
                    }
                }

                using (var checkMenu = new MySqlCommand("SELECT COUNT(*) FROM `MenuItems`;", conn))
                {
                    if (Convert.ToInt32(checkMenu.ExecuteScalar()) == 0)
                    {
                        string seedSql = @"
                            INSERT INTO `MenuItems` (`Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`) VALUES
                            ('Whisker Velvet Latte', 'Coffee', 'HOUSE FAVORITE', 'Made to order', 'Rich double shot house espresso topped with silky steamed milk and hand-poured foam art.', 205.00),
                            ('Oat Milk Cortado', 'Coffee', NULL, 'Plant-based', 'Equal parts bold espresso and velvety steamed oat milk for a smooth, balanced finish.', 185.00),
                            ('Decaf Caramel Macc', 'Coffee', 'POPULAR', 'Decaf available', 'Swiss water decaf espresso layered with vanilla steamed milk and house caramel drizzle.', 215.00),
                            ('Iced Matcha Oat Latte', 'Beverages', 'POPULAR', 'Plant-based', 'Ceremonial Uji matcha whisked to order over creamy oat milk and crystal ice.', 195.00),
                            ('Hibiscus Berry Cold Brew', 'Beverages', NULL, 'Made to order', 'Slow-steeped botanical hibiscus tea shaken with wild berry reduction and citrus zest.', 175.00),
                            ('Smoked Salmon Brioche', 'Food', 'HOUSE FAVORITE', 'Made to order', 'Toasted butter brioche layered with herbed cream cheese, cured salmon, and capers.', 265.00),
                            ('Truffle Mushroom Panini', 'Food', NULL, 'Plant-based', 'Roasted wild mushrooms, caramelized onions, and truffle oil pressed in artisan sourdough.', 245.00),
                            ('Burnt Basque Cheesecake', 'Desserts', 'POPULAR', 'Freshly baked', 'Creamy caramelized-top cheesecake served with warm espresso-infused berry compote.', 190.00),
                            ('Brown Butter Cinnamon Roll', 'Desserts', 'HOUSE FAVORITE', 'Freshly baked', 'Soft brioche spiral swirled with Ceylon cinnamon and topped with vanilla bean glaze.', 155.00);";
                        using var seedMenuCmd = new MySqlCommand(seedSql, conn);
                        seedMenuCmd.ExecuteNonQuery();
                    }
                }

                IsConnected = true;
                LastError = string.Empty;
            }
            catch (Exception ex)
            {
                IsConnected = false;
                LastError = ex.Message;
            }
        }

        private static string? GetActualTableName(MySqlConnection conn, string tableName)
        {
            using var cmd = new MySqlCommand(
                @"SELECT `TABLE_NAME`
                  FROM `INFORMATION_SCHEMA`.`TABLES`
                  WHERE `TABLE_SCHEMA` = DATABASE()
                    AND LOWER(`TABLE_NAME`) = LOWER(@t)
                  LIMIT 1;", conn);
            cmd.Parameters.AddWithValue("@t", tableName);
            return cmd.ExecuteScalar() as string;
        }

        private static void AddColumnIfMissing(MySqlConnection conn, string tableName, string columnName, string columnDefinition)
        {
            string? actualTable = GetActualTableName(conn, tableName);
            if (string.IsNullOrEmpty(actualTable))
                return;

            using var checkCmd = new MySqlCommand(
                @"SELECT COUNT(*)
                  FROM `INFORMATION_SCHEMA`.`COLUMNS`
                  WHERE `TABLE_SCHEMA` = DATABASE()
                    AND `TABLE_NAME` = @t
                    AND LOWER(`COLUMN_NAME`) = LOWER(@c);", conn);
            checkCmd.Parameters.AddWithValue("@t", actualTable);
            checkCmd.Parameters.AddWithValue("@c", columnName);

            if (Convert.ToInt32(checkCmd.ExecuteScalar()) == 0)
            {
                using var alterCmd = new MySqlCommand(
                    $"ALTER TABLE `{EscapeIdentifier(actualTable)}` ADD COLUMN `{EscapeIdentifier(columnName)}` {columnDefinition};",
                    conn);
                alterCmd.ExecuteNonQuery();
            }
        }

        private static void EnsureOrderItemsMenuItemNullable(MySqlConnection conn)
        {
            string? oiTable = GetActualTableName(conn, "OrderItems");
            string? miTable = GetActualTableName(conn, "MenuItems");
            if (string.IsNullOrEmpty(oiTable) || string.IsNullOrEmpty(miTable))
                return;

            string? isNullable;
            using (var nullCmd = new MySqlCommand(
                @"SELECT `IS_NULLABLE`
                  FROM `INFORMATION_SCHEMA`.`COLUMNS`
                  WHERE `TABLE_SCHEMA` = DATABASE()
                    AND `TABLE_NAME` = @t
                    AND LOWER(`COLUMN_NAME`) = 'menuitemid'
                  LIMIT 1;", conn))
            {
                nullCmd.Parameters.AddWithValue("@t", oiTable);
                isNullable = nullCmd.ExecuteScalar() as string;
            }

            if (!string.Equals(isNullable, "NO", StringComparison.OrdinalIgnoreCase))
                return;

            var fkNames = new List<string>();
            using (var fkCmd = new MySqlCommand(
                @"SELECT `CONSTRAINT_NAME`
                  FROM `INFORMATION_SCHEMA`.`KEY_COLUMN_USAGE`
                  WHERE `TABLE_SCHEMA` = DATABASE()
                    AND `TABLE_NAME` = @t
                    AND LOWER(`COLUMN_NAME`) = 'menuitemid'
                    AND `REFERENCED_TABLE_NAME` IS NOT NULL;", conn))
            {
                fkCmd.Parameters.AddWithValue("@t", oiTable);
                using var reader = fkCmd.ExecuteReader();
                while (reader.Read())
                    fkNames.Add(reader.GetString(0));
            }

            foreach (var fkName in fkNames)
            {
                using var dropCmd = new MySqlCommand(
                    $"ALTER TABLE `{EscapeIdentifier(oiTable)}` DROP FOREIGN KEY `{EscapeIdentifier(fkName)}`;",
                    conn);
                dropCmd.ExecuteNonQuery();
            }

            using (var modCmd = new MySqlCommand(
                $"ALTER TABLE `{EscapeIdentifier(oiTable)}` MODIFY COLUMN `MenuItemId` INT NULL;",
                conn))
            {
                modCmd.ExecuteNonQuery();
            }

            using (var addFkCmd = new MySqlCommand(
                $"ALTER TABLE `{EscapeIdentifier(oiTable)}` ADD CONSTRAINT `FK_OrderItems_MenuItems` FOREIGN KEY (`MenuItemId`) REFERENCES `{EscapeIdentifier(miTable)}`(`MenuItemId`) ON DELETE SET NULL;",
                conn))
            {
                addFkCmd.ExecuteNonQuery();
            }
        }

        private static void EnsureOrderStatusColumnsExpanded(MySqlConnection conn)
        {
            string? ordersTable = GetActualTableName(conn, "Orders");
            if (string.IsNullOrEmpty(ordersTable))
                return;

            using var alterCmd = new MySqlCommand(
                $"ALTER TABLE `{EscapeIdentifier(ordersTable)}` " +
                "MODIFY COLUMN `OrderStatus` VARCHAR(50) NOT NULL DEFAULT 'Preparing', " +
                "MODIFY COLUMN `PaymentStatus` VARCHAR(50) NOT NULL;",
                conn);
            alterCmd.ExecuteNonQuery();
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
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    using var cmd = new MySqlCommand(
                        @"SELECT `UserId`, `FullName`, `Email`, `Phone`, `CreatedAt`, `LoyaltyPoints`, `Role`
                          FROM `Users`
                          WHERE (LOWER(`Email`) = LOWER(@u) OR LOWER(`FullName`) = LOWER(@u))
                            AND `PasswordHash` = @h
                          LIMIT 1;", conn);
                    cmd.Parameters.AddWithValue("@u", input);
                    cmd.Parameters.AddWithValue("@h", hash);

                    using var reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        int userId = reader.GetInt32(0);
                        string fullName = reader.GetString(1);
                        string email = reader.GetString(2);
                        string? phone = reader.IsDBNull(3) ? null : reader.GetString(3);
                        DateTime createdAt = reader.GetDateTime(4);
                        int points = reader.GetInt32(5);
                        string role = reader.IsDBNull(6) ? "Customer" : reader.GetString(6);

                        return role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                            ? new AdminAccount(userId, fullName, email, phone, createdAt, points)
                            : new CustomerAccount(userId, fullName, email, phone, createdAt, points);
                    }
                    return null;
                }
                catch (Exception ex)
                {
                    IsConnected = false;
                    LastError = ex.Message;
                }
            }

            var local = _offlineUsers.FirstOrDefault(u =>
                (u.Email.Equals(input, StringComparison.OrdinalIgnoreCase) ||
                 u.FullName.Equals(input, StringComparison.OrdinalIgnoreCase)) &&
                u.PasswordHash == hash);

            if (local.Id <= 0) return null;

            return local.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                ? new AdminAccount(local.Id, local.FullName, local.Email, local.Phone, local.CreatedAt, 100)
                : new CustomerAccount(local.Id, local.FullName, local.Email, local.Phone, local.CreatedAt, 50);
        }

        public (bool Success, string Message, CustomerAccount? User) RegisterUser(string fullName, string email, string? phone, string password)
        {
            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    using (var existsCmd = new MySqlCommand(
                        "SELECT COUNT(*) FROM `Users` WHERE LOWER(`Email`) = LOWER(@e);", conn))
                    {
                        existsCmd.Parameters.AddWithValue("@e", email.Trim());
                        if (Convert.ToInt32(existsCmd.ExecuteScalar()) > 0)
                            return (false, "An account with that email already exists.", null);
                    }

                    using (var insertCmd = new MySqlCommand(
                        @"INSERT INTO `Users` (`FullName`, `Email`, `Phone`, `PasswordHash`, `Role`)
                          VALUES (@n, @e, @p, @h, 'Customer');", conn))
                    {
                        insertCmd.Parameters.AddWithValue("@n", fullName.Trim());
                        insertCmd.Parameters.AddWithValue("@e", email.Trim());
                        insertCmd.Parameters.AddWithValue("@p", string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone.Trim());
                        insertCmd.Parameters.AddWithValue("@h", HashPassword(password));
                        insertCmd.ExecuteNonQuery();
                    }

                    using var fetchCmd = new MySqlCommand(
                        "SELECT `UserId`, `CreatedAt` FROM `Users` WHERE `UserId` = LAST_INSERT_ID();", conn);
                    using var reader = fetchCmd.ExecuteReader();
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
            _offlineUsers.Add((newId, fullName.Trim(), email.Trim(), phone?.Trim(), HashPassword(password), "Customer", created));
            return (true, "Account created in local session mode.", new CustomerAccount(newId, fullName.Trim(), email.Trim(), phone?.Trim(), created));
        }

        public List<MenuItemBase> GetMenuItems(bool includeUnavailable = false)
        {
            var list = new List<MenuItemBase>();
            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    string sql = includeUnavailable
                        ? "SELECT `MenuItemId`, `Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`, `IsAvailable` FROM `MenuItems` ORDER BY `MenuItemId`;"
                        : "SELECT `MenuItemId`, `Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`, `IsAvailable` FROM `MenuItems` WHERE `IsAvailable` = 1 ORDER BY `MenuItemId`;";

                    using var cmd = new MySqlCommand(sql, conn);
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
                            isAvailable: Convert.ToBoolean(reader.GetValue(7))));
                    }
                    return list;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                }
            }

            return includeUnavailable
                ? _offlineMenuItems.ToList()
                : _offlineMenuItems.Where(m => m.IsAvailable).ToList();
        }

        public (bool Success, string Message, MenuItemBase? Item) AddMenuItem(
            string name, string category, string? badge, string dietaryTag, string description, decimal price, bool isAvailable)
        {
            if (string.IsNullOrWhiteSpace(name))
                return (false, "Menu item name is required.", null);
            if (price < 0)
                return (false, "Price cannot be negative.", null);

            string cleanName = name.Trim();
            string cleanCategory = string.IsNullOrWhiteSpace(category) ? "Coffee" : category.Trim();
            string? cleanBadge = string.IsNullOrWhiteSpace(badge) || badge == "(None)" ? null : badge.Trim().ToUpperInvariant();
            string cleanDietary = string.IsNullOrWhiteSpace(dietaryTag) ? "Made to order" : dietaryTag.Trim();
            string cleanDesc = string.IsNullOrWhiteSpace(description) ? "Freshly prepared by CafeBrew." : description.Trim();

            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    using (var cmd = new MySqlCommand(
                        @"INSERT INTO `MenuItems` (`Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`, `IsAvailable`)
                          VALUES (@n, @c, @b, @d, @desc, @p, @avail);", conn))
                    {
                        cmd.Parameters.AddWithValue("@n", cleanName);
                        cmd.Parameters.AddWithValue("@c", cleanCategory);
                        cmd.Parameters.AddWithValue("@b", (object?)cleanBadge ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@d", cleanDietary);
                        cmd.Parameters.AddWithValue("@desc", cleanDesc);
                        cmd.Parameters.AddWithValue("@p", price);
                        cmd.Parameters.AddWithValue("@avail", isAvailable ? 1 : 0);
                        cmd.ExecuteNonQuery();
                    }

                    int newId;
                    using (var idCmd = new MySqlCommand("SELECT LAST_INSERT_ID();", conn))
                    {
                        newId = Convert.ToInt32(idCmd.ExecuteScalar());
                    }

                    var created = MenuItemBase.CreateFromRecord(newId, cleanName, cleanCategory, cleanBadge, cleanDietary, cleanDesc, price, isAvailable);
                    return (true, $"Added '{cleanName}' to MySQL database.", created);
                }
                catch (Exception ex)
                {
                    return (false, "MySQL error adding menu item: " + ex.Message, null);
                }
            }

            int offlineId = _offlineMenuItems.Count == 0 ? 1 : _offlineMenuItems.Max(i => i.MenuItemId) + 1;
            var offlineItem = MenuItemBase.CreateFromRecord(offlineId, cleanName, cleanCategory, cleanBadge, cleanDietary, cleanDesc, price, isAvailable);
            _offlineMenuItems.Add(offlineItem);
            return (true, $"Added '{cleanName}' in local session mode.", offlineItem);
        }

        public (bool Success, string Message) UpdateMenuItem(
            int menuItemId, string name, string category, string? badge, string dietaryTag, string description, decimal price, bool isAvailable)
        {
            if (menuItemId <= 0)
                return (false, "Select a valid menu item to update.");
            if (string.IsNullOrWhiteSpace(name))
                return (false, "Menu item name is required.");
            if (price < 0)
                return (false, "Price cannot be negative.");

            string cleanName = name.Trim();
            string cleanCategory = string.IsNullOrWhiteSpace(category) ? "Coffee" : category.Trim();
            string? cleanBadge = string.IsNullOrWhiteSpace(badge) || badge == "(None)" ? null : badge.Trim().ToUpperInvariant();
            string cleanDietary = string.IsNullOrWhiteSpace(dietaryTag) ? "Made to order" : dietaryTag.Trim();
            string cleanDesc = string.IsNullOrWhiteSpace(description) ? "Freshly prepared by CafeBrew." : description.Trim();

            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    using var cmd = new MySqlCommand(
                        @"UPDATE `MenuItems`
                          SET `Name` = @n,
                              `Category` = @c,
                              `Badge` = @b,
                              `DietaryTag` = @d,
                              `Description` = @desc,
                              `Price` = @p,
                              `IsAvailable` = @avail
                          WHERE `MenuItemId` = @id;", conn);
                    cmd.Parameters.AddWithValue("@id", menuItemId);
                    cmd.Parameters.AddWithValue("@n", cleanName);
                    cmd.Parameters.AddWithValue("@c", cleanCategory);
                    cmd.Parameters.AddWithValue("@b", (object?)cleanBadge ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@d", cleanDietary);
                    cmd.Parameters.AddWithValue("@desc", cleanDesc);
                    cmd.Parameters.AddWithValue("@p", price);
                    cmd.Parameters.AddWithValue("@avail", isAvailable ? 1 : 0);

                    int affected = cmd.ExecuteNonQuery();
                    return affected > 0
                        ? (true, $"Updated '{cleanName}' in MySQL database.")
                        : (false, "Menu item was not found in database.");
                }
                catch (Exception ex)
                {
                    return (false, "MySQL error updating menu item: " + ex.Message);
                }
            }

            int idx = _offlineMenuItems.FindIndex(i => i.MenuItemId == menuItemId);
            if (idx < 0) return (false, "Menu item not found.");
            _offlineMenuItems[idx] = MenuItemBase.CreateFromRecord(menuItemId, cleanName, cleanCategory, cleanBadge, cleanDietary, cleanDesc, price, isAvailable);
            return (true, $"Updated '{cleanName}' in local session mode.");
        }

        public (bool Success, string Message) DeleteMenuItem(int menuItemId)
        {
            if (menuItemId <= 0)
                return (false, "Select a valid menu item to delete.");

            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    using var cmd = new MySqlCommand("DELETE FROM `MenuItems` WHERE `MenuItemId` = @id;", conn);
                    cmd.Parameters.AddWithValue("@id", menuItemId);
                    int affected = cmd.ExecuteNonQuery();

                    return affected > 0
                        ? (true, "Menu item permanently deleted from MySQL database.")
                        : (false, "Menu item was not found in database.");
                }
                catch (Exception ex)
                {
                    return (false, "MySQL error deleting menu item: " + ex.Message);
                }
            }

            int removed = _offlineMenuItems.RemoveAll(i => i.MenuItemId == menuItemId);
            return removed > 0
                ? (true, "Menu item deleted in local session mode.")
                : (false, "Menu item not found.");
        }

        public (bool Success, string Message) SaveOrder(OrderRecord order)
        {
            if (!IsConnected) EnsureDatabaseReady();

            order.ItemsSummary = string.Join(", ", order.Items.Select(i => $"{i.Quantity}x {i.ItemName}"));

            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();
                    using var tx = conn.BeginTransaction();

                    string insertOrderSql = @"
                        INSERT INTO `Orders` (
                            `OrderNumber`, `UserId`, `CustomerName`, `TotalAmount`, `PaymentCategory`, `PaymentMethod`, `PaymentReference`,
                            `OrderType`, `CustomerNotes`, `PaymentStatus`, `OrderStatus`,
                            `DeliveryAddress`, `DeliveryBranch`, `DeliveryLatitude`, `DeliveryLongitude`, `DeliveryDistanceKm`, `DeliveryFee`, `EstimatedDeliveryMinutes`
                        )
                        VALUES (
                            @num, @uid, @cname, @total, @pcat, @pmeth, @pref,
                            @otype, @notes, @pstat, @ostat,
                            @daddr, @dbranch, @dlat, @dlng, @ddist, @dfee, @deta
                        );";

                    using (var cmd = new MySqlCommand(insertOrderSql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@num", order.OrderNumber);
                        cmd.Parameters.AddWithValue("@uid", order.UserId.HasValue ? (object)order.UserId.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@cname", order.CustomerName);
                        cmd.Parameters.AddWithValue("@total", order.TotalAmount);
                        cmd.Parameters.AddWithValue("@pcat", order.PaymentCategory);
                        cmd.Parameters.AddWithValue("@pmeth", order.PaymentMethod);
                        cmd.Parameters.AddWithValue("@pref", string.IsNullOrWhiteSpace(order.PaymentReference) ? (object)DBNull.Value : order.PaymentReference);
                        cmd.Parameters.AddWithValue("@otype", order.OrderType);
                        cmd.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(order.CustomerNotes) ? (object)DBNull.Value : order.CustomerNotes);
                        cmd.Parameters.AddWithValue("@pstat", order.PaymentStatus);
                        cmd.Parameters.AddWithValue("@ostat", order.OrderStatus);
                        cmd.Parameters.AddWithValue("@daddr", string.IsNullOrWhiteSpace(order.DeliveryAddress) ? (object)DBNull.Value : order.DeliveryAddress);
                        cmd.Parameters.AddWithValue("@dbranch", string.IsNullOrWhiteSpace(order.DeliveryBranch) ? (object)DBNull.Value : order.DeliveryBranch);
                        cmd.Parameters.AddWithValue("@dlat", order.DeliveryLatitude.HasValue ? (object)order.DeliveryLatitude.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@dlng", order.DeliveryLongitude.HasValue ? (object)order.DeliveryLongitude.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@ddist", order.DeliveryDistanceKm.HasValue ? (object)order.DeliveryDistanceKm.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@dfee", order.DeliveryFee);
                        cmd.Parameters.AddWithValue("@deta", order.EstimatedDeliveryMinutes.HasValue ? (object)order.EstimatedDeliveryMinutes.Value : DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }

                    int orderId;
                    using (var idCmd = new MySqlCommand("SELECT LAST_INSERT_ID();", conn, tx))
                    {
                        orderId = Convert.ToInt32(idCmd.ExecuteScalar());
                        order.OrderId = orderId;
                    }

                    foreach (var item in order.Items)
                    {
                        using var itemCmd = new MySqlCommand(
                            @"INSERT INTO `OrderItems` (`OrderId`, `MenuItemId`, `ItemName`, `UnitPrice`, `Quantity`)
                              VALUES (@oid, @mid, @iname, @price, @qty);", conn, tx);
                        itemCmd.Parameters.AddWithValue("@oid", orderId);
                        itemCmd.Parameters.AddWithValue("@mid", item.MenuItemId > 0 ? (object)item.MenuItemId : DBNull.Value);
                        itemCmd.Parameters.AddWithValue("@iname", item.ItemName);
                        itemCmd.Parameters.AddWithValue("@price", item.UnitPrice);
                        itemCmd.Parameters.AddWithValue("@qty", item.Quantity);
                        itemCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return (true, $"Order saved to MySQL ({_databaseName}).");
                }
                catch (Exception ex)
                {
                    order.OrderId = _nextOfflineOrderId++;
                    _offlineOrders.Insert(0, order);
                    return (false, "Saved locally (MySQL unavailable: " + ex.Message + ")");
                }
            }

            order.OrderId = _nextOfflineOrderId++;
            _offlineOrders.Insert(0, order);
            return (false, "Saved in local session mode (MySQL server not running or dbconfig.txt needs updating).");
        }

        public List<OrderRecord> GetOrdersForUser(int? userId)
        {
            var all = GetAllOrders();
            return userId.HasValue
                ? all.Where(o => o.UserId == userId.Value).ToList()
                : all.Take(20).ToList();
        }

        public List<OrderRecord> GetAllOrders()
        {
            if (!IsConnected) EnsureDatabaseReady();

            var orders = new List<OrderRecord>();
            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    using (var cmd = new MySqlCommand(
                        @"SELECT `OrderId`, `OrderNumber`, `UserId`, `CustomerName`, `TotalAmount`, `PaymentCategory`, `PaymentMethod`, `PaymentReference`,
                                 `OrderType`, `CustomerNotes`, `PaymentStatus`, `OrderStatus`, `CreatedAt`,
                                 `DeliveryAddress`, `DeliveryBranch`, `DeliveryLatitude`, `DeliveryLongitude`, `DeliveryDistanceKm`, `DeliveryFee`, `EstimatedDeliveryMinutes`
                          FROM `Orders`
                          ORDER BY `CreatedAt` DESC, `OrderId` DESC;", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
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
                                CustomerNotes = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                PaymentStatus = reader.GetString(10),
                                OrderStatus = reader.GetString(11),
                                CreatedAt = reader.GetDateTime(12),
                                DeliveryAddress = reader.IsDBNull(13) ? null : reader.GetString(13),
                                DeliveryBranch = reader.IsDBNull(14) ? null : reader.GetString(14),
                                DeliveryLatitude = reader.IsDBNull(15) ? null : reader.GetDouble(15),
                                DeliveryLongitude = reader.IsDBNull(16) ? null : reader.GetDouble(16),
                                DeliveryDistanceKm = reader.IsDBNull(17) ? null : reader.GetDecimal(17),
                                DeliveryFee = reader.IsDBNull(18) ? 0m : reader.GetDecimal(18),
                                EstimatedDeliveryMinutes = reader.IsDBNull(19) ? null : reader.GetInt32(19)
                            });
                        }
                    }

                    var itemMap = new Dictionary<int, List<OrderItemRecord>>();
                    using (var itemCmd = new MySqlCommand(
                        "SELECT `OrderId`, `MenuItemId`, `ItemName`, `UnitPrice`, `Quantity` FROM `OrderItems`;", conn))
                    using (var itemReader = itemCmd.ExecuteReader())
                    {
                        while (itemReader.Read())
                        {
                            int oid = itemReader.GetInt32(0);
                            if (!itemMap.TryGetValue(oid, out var list))
                            {
                                list = new List<OrderItemRecord>();
                                itemMap[oid] = list;
                            }
                            list.Add(new OrderItemRecord
                            {
                                MenuItemId = itemReader.IsDBNull(1) ? 0 : itemReader.GetInt32(1),
                                ItemName = itemReader.GetString(2),
                                UnitPrice = itemReader.GetDecimal(3),
                                Quantity = itemReader.GetInt32(4)
                            });
                        }
                    }

                    foreach (var o in orders)
                    {
                        if (itemMap.TryGetValue(o.OrderId, out var items))
                        {
                            o.Items = items;
                            o.ItemsSummary = string.Join(", ", items.Select(i => $"{i.Quantity}x {i.ItemName}"));
                        }
                    }

                    return orders;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                }
            }

            return _offlineOrders.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.OrderId).ToList();
        }

        public (bool Success, string Message) UpdateOrderPaymentDetails(
            int orderId, string paymentCategory, string paymentMethod, string? paymentReference, string paymentStatus)
        {
            if (orderId <= 0)
                return (false, "Order reference is invalid.");

            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    using var cmd = new MySqlCommand(
                        @"UPDATE `Orders`
                          SET `PaymentCategory` = @pcat,
                              `PaymentMethod` = @pmeth,
                              `PaymentReference` = @pref,
                              `PaymentStatus` = @pstat
                          WHERE `OrderId` = @id;", conn);
                    cmd.Parameters.AddWithValue("@id", orderId);
                    cmd.Parameters.AddWithValue("@pcat", paymentCategory.Trim());
                    cmd.Parameters.AddWithValue("@pmeth", paymentMethod.Trim());
                    cmd.Parameters.AddWithValue("@pref", string.IsNullOrWhiteSpace(paymentReference) ? (object)DBNull.Value : paymentReference.Trim());
                    cmd.Parameters.AddWithValue("@pstat", paymentStatus.Trim());

                    int affected = cmd.ExecuteNonQuery();
                    return affected > 0
                        ? (true, $"Payment updated to {paymentCategory} ({paymentMethod}).")
                        : (false, "Order not found in database.");
                }
                catch (Exception ex)
                {
                    return (false, "MySQL error updating payment: " + ex.Message);
                }
            }

            var target = _offlineOrders.FirstOrDefault(o => o.OrderId == orderId);
            if (target == null) return (false, "Order not found.");
            target.PaymentCategory = paymentCategory.Trim();
            target.PaymentMethod = paymentMethod.Trim();
            target.PaymentReference = paymentReference?.Trim();
            target.PaymentStatus = paymentStatus.Trim();
            return (true, $"Payment updated to {paymentCategory} ({paymentMethod}) in local session mode.");
        }

        public (bool Success, string Message) UpdateOrderStatus(int orderId, string orderStatus, string paymentStatus)
        {
            if (orderId <= 0)
                return (false, "Select a valid order to update.");

            string cleanOrderStatus = (orderStatus ?? string.Empty).Trim();
            string cleanPaymentStatus = (paymentStatus ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(cleanOrderStatus))
                return (false, "Order status cannot be empty.");
            if (string.IsNullOrWhiteSpace(cleanPaymentStatus))
                return (false, "Payment status cannot be empty.");
            if (cleanOrderStatus.Length > 50 || cleanPaymentStatus.Length > 50)
                return (false, "Status text must be 50 characters or fewer.");

            if (!IsConnected) EnsureDatabaseReady();

            if (IsConnected)
            {
                try
                {
                    using var conn = new MySqlConnection(BuildConnectionString(_databaseName));
                    conn.Open();

                    using var cmd = new MySqlCommand(
                        "UPDATE `Orders` SET `OrderStatus` = @os, `PaymentStatus` = @ps WHERE `OrderId` = @id;", conn);
                    cmd.Parameters.AddWithValue("@id", orderId);
                    cmd.Parameters.AddWithValue("@os", cleanOrderStatus);
                    cmd.Parameters.AddWithValue("@ps", cleanPaymentStatus);

                    int affected = cmd.ExecuteNonQuery();
                    return affected > 0
                        ? (true, $"Updated order status to '{cleanOrderStatus}' and payment to '{cleanPaymentStatus}'.")
                        : (false, "Order was not found in database.");
                }
                catch (Exception ex)
                {
                    return (false, "MySQL error updating order status: " + ex.Message);
                }
            }

            var target = _offlineOrders.FirstOrDefault(o => o.OrderId == orderId);
            if (target == null) return (false, "Order not found.");
            target.OrderStatus = cleanOrderStatus;
            target.PaymentStatus = cleanPaymentStatus;
            return (true, $"Updated order status to '{cleanOrderStatus}' and payment to '{cleanPaymentStatus}' in local session mode.");
        }

        public SalesSummary GetSalesSummary()
        {
            var orders = GetAllOrders();
            var menuItems = GetMenuItems(includeUnavailable: true);
            var activeOrders = orders.Where(o => !o.OrderStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
            DateTime today = DateTime.Today;
            var todayOrders = activeOrders.Where(o => o.CreatedAt.Date == today).ToList();

            string topSeller = "No sales yet";
            var topGroup = activeOrders
                .SelectMany(o => o.Items)
                .GroupBy(i => i.ItemName)
                .Select(g => new { Name = g.Key, Qty = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.Qty)
                .FirstOrDefault();

            if (topGroup != null)
                topSeller = $"{topGroup.Name} ({topGroup.Qty} sold)";

            decimal totalRevenue = activeOrders.Sum(o => o.TotalAmount);

            return new SalesSummary
            {
                TotalRevenue = totalRevenue,
                TodayRevenue = todayOrders.Sum(o => o.TotalAmount),
                TotalOrders = orders.Count,
                TodayOrders = todayOrders.Count,
                PreparingOrders = orders.Count(o =>
                    !o.OrderStatus.Equals("Completed", StringComparison.OrdinalIgnoreCase) &&
                    !o.OrderStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)),
                CompletedOrders = orders.Count(o => o.OrderStatus.Equals("Completed", StringComparison.OrdinalIgnoreCase)),
                CancelledOrders = orders.Count(o => o.OrderStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)),
                AverageOrderValue = activeOrders.Count > 0 ? totalRevenue / activeOrders.Count : 0m,
                OnlineRevenue = activeOrders
                    .Where(o => o.PaymentCategory.Equals("Online", StringComparison.OrdinalIgnoreCase)
                             || o.PaymentCategory.Equals("Cashless", StringComparison.OrdinalIgnoreCase))
                    .Sum(o => o.TotalAmount),
                F2FRevenue = activeOrders
                    .Where(o => !o.PaymentCategory.Equals("Online", StringComparison.OrdinalIgnoreCase)
                             && !o.PaymentCategory.Equals("Cashless", StringComparison.OrdinalIgnoreCase))
                    .Sum(o => o.TotalAmount),
                TopSellingItem = topSeller,
                ActiveMenuItemsCount = menuItems.Count(m => m.IsAvailable),
                TotalMenuItemsCount = menuItems.Count
            };
        }

        private static List<MenuItemBase> CreateDefaultMenuItems() => new()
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
