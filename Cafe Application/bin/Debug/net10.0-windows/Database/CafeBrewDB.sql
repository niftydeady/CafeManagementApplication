IF DB_ID('CafeBrewDB') IS NULL
BEGIN
    CREATE DATABASE CafeBrewDB;
END
GO

USE CafeBrewDB;
GO

IF OBJECT_ID('OrderItems', 'U') IS NOT NULL DROP TABLE OrderItems;
IF OBJECT_ID('Orders', 'U') IS NOT NULL DROP TABLE Orders;
IF OBJECT_ID('MenuItems', 'U') IS NOT NULL DROP TABLE MenuItems;
IF OBJECT_ID('Users', 'U') IS NOT NULL DROP TABLE Users;
GO

CREATE TABLE Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    Phone NVARCHAR(30) NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
    LoyaltyPoints INT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
);

CREATE TABLE MenuItems (
    MenuItemId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Category NVARCHAR(50) NOT NULL,       -- Coffee, Beverages, Food, Desserts
    Badge NVARCHAR(40) NULL,              -- HOUSE FAVORITE, POPULAR, NEW
    DietaryTag NVARCHAR(50) NOT NULL,     -- Made to order, Plant-based, Decaf available, Freshly baked
    Description NVARCHAR(300) NOT NULL,
    Price DECIMAL(10, 2) NOT NULL,
    IsAvailable BIT NOT NULL DEFAULT 1
);

CREATE TABLE Orders (
    OrderId INT IDENTITY(1,1) PRIMARY KEY,
    OrderNumber NVARCHAR(30) NOT NULL UNIQUE,
    UserId INT NULL FOREIGN KEY REFERENCES Users(UserId),
    CustomerName NVARCHAR(100) NOT NULL,
    TotalAmount DECIMAL(10, 2) NOT NULL,
    PaymentCategory NVARCHAR(20) NOT NULL,      -- 'F2F' or 'Online'
    PaymentMethod NVARCHAR(50) NOT NULL,        -- 'Cash at Counter', 'In-Store Card Terminal', 'GCash', 'Maya', 'Credit/Debit Card'
    PaymentReference NVARCHAR(100) NULL,
    OrderType NVARCHAR(30) NOT NULL,            -- 'Dine-In', 'Store Pickup', 'Local Delivery'
    CustomerNotes NVARCHAR(255) NULL,
    PaymentStatus NVARCHAR(40) NOT NULL,        -- 'Pending (Pay at Counter)' or 'Paid (Online)'
    OrderStatus NVARCHAR(30) NOT NULL DEFAULT 'Preparing',
    CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE()
);

CREATE TABLE OrderItems (
    OrderItemId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL FOREIGN KEY REFERENCES Orders(OrderId) ON DELETE CASCADE,
    MenuItemId INT NOT NULL FOREIGN KEY REFERENCES MenuItems(MenuItemId),
    ItemName NVARCHAR(100) NOT NULL,
    UnitPrice DECIMAL(10, 2) NOT NULL,
    Quantity INT NOT NULL
);

INSERT INTO MenuItems (Name, Category, Badge, DietaryTag, Description, Price)
VALUES
('Whisker Velvet Latte', 'Coffee', 'HOUSE FAVORITE', 'Made to order', 'Rich double shot house espresso topped with silky steamed milk and hand-poured foam art.', 205.00),
('Oat Milk Cortado', 'Coffee', NULL, 'Plant-based', 'Equal parts bold espresso and velvety steamed oat milk for a smooth, balanced finish.', 185.00),
('Decaf Caramel Macc', 'Coffee', 'POPULAR', 'Decaf available', 'Swiss water decaf espresso layered with vanilla steamed milk and house caramel drizzle.', 215.00),
('Iced Matcha Oat Latte', 'Beverages', 'POPULAR', 'Plant-based', 'Ceremonial Uji matcha whisked to order over creamy oat milk and crystal ice.', 195.00),
('Hibiscus Berry Cold Brew', 'Beverages', NULL, 'Made to order', 'Slow-steeped botanical hibiscus tea shaken with wild berry reduction and citrus zest.', 175.00),
('Smoked Salmon Brioche', 'Food', 'HOUSE FAVORITE', 'Made to order', 'Toasted butter brioche layered with herbed cream cheese, cured salmon, and capers.', 265.00),
('Truffle Mushroom Panini', 'Food', NULL, 'Plant-based', 'Roasted wild mushrooms, caramelized onions, and truffle oil pressed in artisan sourdough.', 245.00),
('Burnt Basque Cheesecake', 'Desserts', 'POPULAR', 'Freshly baked', 'Creamy caramelized-top cheesecake served with warm espresso-infused berry compote.', 190.00),
('Brown Butter Cinnamon Roll', 'Desserts', 'HOUSE FAVORITE', 'Freshly baked', 'Soft brioche spiral swirled with Ceylon cinnamon and topped with vanilla bean glaze.', 155.00);
GO
