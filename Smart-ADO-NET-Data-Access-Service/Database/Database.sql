CREATE DATABASE SmartAdoNetDb;
GO
USE SmartAdoNetDb;
GO

CREATE TABLE dbo.Products
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    Price DECIMAL(18,2) NOT NULL CHECK (Price > 0),
    Stock INT NOT NULL CHECK (Stock >= 0),
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.ProductLogs
(
    LogId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL,
    Action NVARCHAR(20) NOT NULL,
    Details NVARCHAR(500) NULL,
    LoggedAt DATETIME2 NOT NULL CONSTRAINT DF_ProductLogs_LoggedAt DEFAULT SYSUTCDATETIME()
);
GO

INSERT INTO dbo.Products (Name, Description, Price, Stock)
VALUES
('Laptop', 'Demo laptop product', 55000.00, 10),
('Wireless Mouse', 'Optical wireless mouse', 799.00, 35),
('Keyboard', 'USB keyboard', 1199.00, 20);
GO
