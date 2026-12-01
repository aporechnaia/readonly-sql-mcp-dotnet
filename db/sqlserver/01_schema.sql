-- Sample "shop" database for readonly-sql-mcp-dotnet (SQL Server 2016+).
-- Safe to re-run: drops and recreates all tables.

IF DB_ID('shop_demo') IS NULL
    CREATE DATABASE shop_demo;
GO

USE shop_demo;
GO

DROP TABLE IF EXISTS dbo.order_items, dbo.orders, dbo.products, dbo.customers;

CREATE TABLE dbo.customers (
    customer_id  uniqueidentifier NOT NULL CONSTRAINT PK_customers PRIMARY KEY
                 CONSTRAINT DF_customers_id DEFAULT NEWSEQUENTIALID(),
    full_name    nvarchar(200)    NOT NULL,
    email        nvarchar(320)    NOT NULL CONSTRAINT UQ_customers_email UNIQUE,
    country      nvarchar(100)    NOT NULL,
    created_at   datetimeoffset   NOT NULL CONSTRAINT DF_customers_created DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE dbo.products (
    product_id   uniqueidentifier NOT NULL CONSTRAINT PK_products PRIMARY KEY
                 CONSTRAINT DF_products_id DEFAULT NEWSEQUENTIALID(),
    name         nvarchar(200)    NOT NULL CONSTRAINT UQ_products_name UNIQUE,
    category     nvarchar(100)    NOT NULL,
    price        decimal(10, 2)   NOT NULL CONSTRAINT CK_products_price CHECK (price > 0)
);

CREATE TABLE dbo.orders (
    order_id     uniqueidentifier NOT NULL CONSTRAINT PK_orders PRIMARY KEY
                 CONSTRAINT DF_orders_id DEFAULT NEWSEQUENTIALID(),
    customer_id  uniqueidentifier NOT NULL
                 CONSTRAINT FK_orders_customers REFERENCES dbo.customers (customer_id),
    ordered_at   datetimeoffset   NOT NULL,
    status       nvarchar(20)     NOT NULL
                 CONSTRAINT CK_orders_status CHECK (status IN ('new', 'paid', 'shipped', 'cancelled'))
);

CREATE TABLE dbo.order_items (
    order_id     uniqueidentifier NOT NULL
                 CONSTRAINT FK_order_items_orders REFERENCES dbo.orders (order_id) ON DELETE CASCADE,
    product_id   uniqueidentifier NOT NULL
                 CONSTRAINT FK_order_items_products REFERENCES dbo.products (product_id),
    quantity     int              NOT NULL CONSTRAINT CK_order_items_quantity CHECK (quantity > 0),
    unit_price   decimal(10, 2)   NOT NULL,
    CONSTRAINT PK_order_items PRIMARY KEY (order_id, product_id)
);
GO
