IF DB_ID(N'ShopDb') IS NULL
    CREATE DATABASE ShopDb;
GO

USE ShopDb;
GO

DROP TABLE IF EXISTS Reviews, Favorites, CartItems, OrderItems, Orders, PickupPoints, Clothings, Categories, Users;
GO

CREATE TABLE Users (
    Id INT IDENTITY PRIMARY KEY,
    Login NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(200) NOT NULL,
    Role NVARCHAR(20) NOT NULL DEFAULT N'User' CHECK (Role IN (N'User', N'Admin'))
);

CREATE TABLE Categories (
    Id INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE Clothings (
    Id INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Price DECIMAL(10, 2) NOT NULL CHECK (Price > 0),
    Description NVARCHAR(MAX) NOT NULL DEFAULT N'',
    ImagePath NVARCHAR(260) NULL,
    PackQuantity INT NULL CHECK (PackQuantity > 0),
    StockQuantity INT NOT NULL DEFAULT 0 CHECK (StockQuantity >= 0),
    IsAvailable BIT NOT NULL DEFAULT 1,
    CategoryId INT NOT NULL REFERENCES Categories(Id)
);

CREATE TABLE PickupPoints (
    Id INT IDENTITY PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Address NVARCHAR(300) NOT NULL
);

CREATE TABLE Orders (
    Id INT IDENTITY PRIMARY KEY,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Status NVARCHAR(30) NOT NULL DEFAULT N'Оформлен'
        CHECK (Status IN (N'Оформлен', N'В обработке', N'Передан в доставку', N'Готов к выдаче', N'Получен', N'Отменён')),
    TotalPrice DECIMAL(10, 2) NOT NULL,
    DeliveryType NVARCHAR(20) NOT NULL CHECK (DeliveryType IN (N'Pickup', N'Delivery')),
    DeliveryAddress NVARCHAR(300) NULL,
    UserId INT NOT NULL REFERENCES Users(Id),
    PickupPointId INT NULL REFERENCES PickupPoints(Id),
    CHECK ((DeliveryType = N'Pickup' AND PickupPointId IS NOT NULL AND DeliveryAddress IS NULL)
        OR (DeliveryType = N'Delivery' AND DeliveryAddress IS NOT NULL AND PickupPointId IS NULL))
);

CREATE TABLE OrderItems (
    Id INT IDENTITY PRIMARY KEY,
    Quantity INT NOT NULL CHECK (Quantity > 0),
    PriceAtPurchase DECIMAL(10, 2) NOT NULL,
    OrderId INT NOT NULL REFERENCES Orders(Id) ON DELETE CASCADE,
    ClothingId INT NOT NULL REFERENCES Clothings(Id),
    UNIQUE (OrderId, ClothingId)
);

CREATE TABLE CartItems (
    Id INT IDENTITY PRIMARY KEY,
    Quantity INT NOT NULL CHECK (Quantity > 0),
    UserId INT NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    ClothingId INT NOT NULL REFERENCES Clothings(Id),
    UNIQUE (UserId, ClothingId)
);

CREATE TABLE Favorites (
    Id INT IDENTITY PRIMARY KEY,
    UserId INT NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    ClothingId INT NOT NULL REFERENCES Clothings(Id),
    UNIQUE (UserId, ClothingId)
);

CREATE TABLE Reviews (
    Id INT IDENTITY PRIMARY KEY,
    Rating INT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Text NVARCHAR(2000) NOT NULL DEFAULT N'',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UserId INT NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    ClothingId INT NOT NULL REFERENCES Clothings(Id),
    UNIQUE (UserId, ClothingId)
);
GO

INSERT INTO Categories (Name) VALUES (N'Одежда'), (N'Аксессуары'), (N'Канцелярия');

INSERT INTO Clothings (Name, Price, Description, ImagePath, PackQuantity, StockQuantity, IsAvailable, CategoryId) VALUES
    (N'Футболка', 790, N'Хлопковая футболка с логотипом GMWOG', N'/images/t-shirt.jpg', NULL, 25, 1, 1),
    (N'Худи', 2490, N'Тёплое худи на флисе', N'/images/hoodie.jpg', NULL, 10, 1, 1),
    (N'Носки', 350, N'Набор носков', NULL, 3, 40, 1, 1),
    (N'Брелок', 150, N'Металлический брелок', NULL, NULL, 0, 1, 2),
    (N'Значки', 200, N'Набор значков', NULL, 5, 30, 0, 2),
    (N'Ручка гелевая', 60, N'Синяя гелевая ручка', NULL, 10, 100, 1, 3);

INSERT INTO PickupPoints (Name, Address) VALUES
    (N'ПВЗ на Ленинградском', N'Москва, Ленинградский пр-т, 49'),
    (N'ПВЗ у метро Аэропорт', N'Москва, ул. Черняховского, 4');
GO
