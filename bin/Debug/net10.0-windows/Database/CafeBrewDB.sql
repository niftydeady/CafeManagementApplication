-- CafeBrew MySQL / MariaDB Schema (compatible with SQLyog, XAMPP, MySQL 5.7/8.x, MariaDB)
-- Safe to re-run: creates missing tables, upgrades status column lengths, and seeds default records without wiping existing orders.

CREATE DATABASE IF NOT EXISTS `CafeBrewDB`
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE `CafeBrewDB`;

CREATE TABLE IF NOT EXISTS `Users` (
    `UserId` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `FullName` VARCHAR(100) NOT NULL,
    `Email` VARCHAR(150) NOT NULL,
    `Phone` VARCHAR(30) NULL,
    `PasswordHash` VARCHAR(255) NOT NULL,
    `Role` VARCHAR(20) NOT NULL DEFAULT 'Customer',
    `LoyaltyPoints` INT NOT NULL DEFAULT 0,
    `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY `UQ_Users_Email` (`Email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `MenuItems` (
    `MenuItemId` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `Name` VARCHAR(100) NOT NULL,
    `Category` VARCHAR(50) NOT NULL,
    `Badge` VARCHAR(40) NULL,
    `DietaryTag` VARCHAR(50) NOT NULL,
    `Description` VARCHAR(300) NOT NULL,
    `Price` DECIMAL(10, 2) NOT NULL,
    `IsAvailable` TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `Orders` (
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
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `OrderItems` (
    `OrderItemId` INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    `OrderId` INT NOT NULL,
    `MenuItemId` INT NULL,
    `ItemName` VARCHAR(100) NOT NULL,
    `UnitPrice` DECIMAL(10, 2) NOT NULL,
    `Quantity` INT NOT NULL,
    CONSTRAINT `FK_OrderItems_Orders` FOREIGN KEY (`OrderId`) REFERENCES `Orders`(`OrderId`) ON DELETE CASCADE,
    CONSTRAINT `FK_OrderItems_MenuItems` FOREIGN KEY (`MenuItemId`) REFERENCES `MenuItems`(`MenuItemId`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Safe migration for existing CafeBrewDB installations (allows free custom admin statuses up to 50 chars)
ALTER TABLE `Orders`
    MODIFY COLUMN `OrderStatus` VARCHAR(50) NOT NULL DEFAULT 'Preparing',
    MODIFY COLUMN `PaymentStatus` VARCHAR(50) NOT NULL;

-- Default accounts (password for both: Cafe1234)
INSERT IGNORE INTO `Users` (`FullName`, `Email`, `Phone`, `PasswordHash`, `Role`, `LoyaltyPoints`)
VALUES
('CafeBrew Admin', 'admin@cafebrew.ph', '0917-555-0199', '17D451E778025C4851CFF46969127C2C8053CFDF347FC20A5583CA719615111F', 'Admin', 100),
('CafeBrew Member', 'customer@cafebrew.ph', '0917-555-0142', '17D451E778025C4851CFF46969127C2C8053CFDF347FC20A5583CA719615111F', 'Customer', 50);

-- Seed menu items only if MenuItems is currently empty
INSERT INTO `MenuItems` (`Name`, `Category`, `Badge`, `DietaryTag`, `Description`, `Price`)
SELECT seed.`Name`, seed.`Category`, seed.`Badge`, seed.`DietaryTag`, seed.`Description`, seed.`Price`
FROM (
    SELECT 'Whisker Velvet Latte' AS `Name`, 'Coffee' AS `Category`, 'HOUSE FAVORITE' AS `Badge`, 'Made to order' AS `DietaryTag`, 'Rich double shot house espresso topped with silky steamed milk and hand-poured foam art.' AS `Description`, 205.00 AS `Price`
    UNION ALL SELECT 'Oat Milk Cortado', 'Coffee', NULL, 'Plant-based', 'Equal parts bold espresso and velvety steamed oat milk for a smooth, balanced finish.', 185.00
    UNION ALL SELECT 'Decaf Caramel Macc', 'Coffee', 'POPULAR', 'Decaf available', 'Swiss water decaf espresso layered with vanilla steamed milk and house caramel drizzle.', 215.00
    UNION ALL SELECT 'Iced Matcha Oat Latte', 'Beverages', 'POPULAR', 'Plant-based', 'Ceremonial Uji matcha whisked to order over creamy oat milk and crystal ice.', 195.00
    UNION ALL SELECT 'Hibiscus Berry Cold Brew', 'Beverages', NULL, 'Made to order', 'Slow-steeped botanical hibiscus tea shaken with wild berry reduction and citrus zest.', 175.00
    UNION ALL SELECT 'Smoked Salmon Brioche', 'Food', 'HOUSE FAVORITE', 'Made to order', 'Toasted butter brioche layered with herbed cream cheese, cured salmon, and capers.', 265.00
    UNION ALL SELECT 'Truffle Mushroom Panini', 'Food', NULL, 'Plant-based', 'Roasted wild mushrooms, caramelized onions, and truffle oil pressed in artisan sourdough.', 245.00
    UNION ALL SELECT 'Burnt Basque Cheesecake', 'Desserts', 'POPULAR', 'Freshly baked', 'Creamy caramelized-top cheesecake served with warm espresso-infused berry compote.', 190.00
    UNION ALL SELECT 'Brown Butter Cinnamon Roll', 'Desserts', 'HOUSE FAVORITE', 'Freshly baked', 'Soft brioche spiral swirled with Ceylon cinnamon and topped with vanilla bean glaze.', 155.00
) AS seed
WHERE NOT EXISTS (SELECT 1 FROM `MenuItems`);

-- Optional full reset (uncomment ONLY if you want to erase all existing CafeBrewDB tables and data):
-- DROP TABLE IF EXISTS `OrderItems`;
-- DROP TABLE IF EXISTS `Orders`;
-- DROP TABLE IF EXISTS `MenuItems`;
-- DROP TABLE IF EXISTS `Users`;
