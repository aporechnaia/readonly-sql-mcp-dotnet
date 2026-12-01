-- Sample data: same customers, products and relationships as the PostgreSQL version.

USE shop_demo;
GO

INSERT INTO dbo.customers (full_name, email, country, created_at) VALUES
    (N'Emma Johnson',    N'emma.johnson@example.com',    N'USA',       '2025-03-12T00:00:00+00:00'),
    (N'Liam Smith',      N'liam.smith@example.com',      N'Canada',    '2025-04-02T00:00:00+00:00'),
    (N'Olivia Brown',    N'olivia.brown@example.com',    N'UK',        '2025-04-18T00:00:00+00:00'),
    (N'Noah Davis',      N'noah.davis@example.com',      N'USA',       '2025-05-07T00:00:00+00:00'),
    (N'Sophia Martin',   N'sophia.martin@example.com',   N'France',    '2025-05-21T00:00:00+00:00'),
    (N'Lucas Fischer',   N'lucas.fischer@example.com',   N'Germany',   '2025-06-03T00:00:00+00:00'),
    (N'Mia Rossi',       N'mia.rossi@example.com',       N'Italy',     '2025-06-15T00:00:00+00:00'),
    (N'Ethan Wilson',    N'ethan.wilson@example.com',    N'Australia', '2025-07-01T00:00:00+00:00'),
    (N'Ava Garcia',      N'ava.garcia@example.com',      N'Spain',     '2025-07-19T00:00:00+00:00'),
    (N'Mason Clark',     N'mason.clark@example.com',     N'USA',       '2025-08-04T00:00:00+00:00'),
    (N'Isabella Lopez',  N'isabella.lopez@example.com',  N'Mexico',    '2025-08-22T00:00:00+00:00'),
    (N'Logan Walker',    N'logan.walker@example.com',    N'Canada',    '2025-09-09T00:00:00+00:00'),
    (N'Charlotte Hall',  N'charlotte.hall@example.com',  N'UK',        '2025-09-27T00:00:00+00:00'),
    (N'Elijah Young',    N'elijah.young@example.com',    N'USA',       '2025-10-11T00:00:00+00:00'),
    (N'Amelia King',     N'amelia.king@example.com',     N'Ireland',   '2025-10-30T00:00:00+00:00'),
    (N'James Wright',    N'james.wright@example.com',    N'UK',        '2025-11-14T00:00:00+00:00'),
    (N'Harper Scott',    N'harper.scott@example.com',    N'Canada',    '2025-12-02T00:00:00+00:00'),
    (N'Benjamin Green',  N'benjamin.green@example.com',  N'USA',       '2026-01-20T00:00:00+00:00'),
    (N'Evelyn Adams',    N'evelyn.adams@example.com',    N'Australia', '2026-02-08T00:00:00+00:00'),
    (N'Henry Baker',     N'henry.baker@example.com',     N'Germany',   '2026-03-01T00:00:00+00:00');

INSERT INTO dbo.products (name, category, price) VALUES
    (N'Wireless Mouse',                        N'Electronics',  24.99),
    (N'Mechanical Keyboard',                   N'Electronics',  89.00),
    (N'USB-C Hub',                             N'Electronics',  39.50),
    (N'27-inch Monitor',                       N'Electronics', 279.00),
    (N'Noise-Cancelling Headphones',           N'Electronics', 199.00),
    (N'Laptop Stand',                          N'Office',       45.00),
    (N'Desk Lamp',                             N'Home',         32.00),
    (N'Office Chair',                          N'Office',      249.00),
    (N'Notebook A5',                           N'Office',        6.50),
    (N'Gel Pens (10 pack)',                    N'Office',        9.90),
    (N'Coffee Mug',                            N'Home',         12.00),
    (N'Clean Code',                            N'Books',        37.99),
    (N'The Pragmatic Programmer',              N'Books',        42.50),
    (N'Designing Data-Intensive Applications', N'Books',        49.90),
    (N'Water Bottle',                          N'Home',         18.00);

-- 50 orders; customers are numbered by signup date, the 3 newest have no orders.
WITH g AS (
    SELECT TOP (50) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects
), c AS (
    SELECT customer_id, ROW_NUMBER() OVER (ORDER BY created_at) AS n
    FROM dbo.customers
)
INSERT INTO dbo.orders (customer_id, ordered_at, status)
SELECT c.customer_id,
       DATEADD(hour, g.n * 149, CAST('2026-01-03T10:00:00+00:00' AS datetimeoffset)),
       CASE
           WHEN g.n > 45     THEN 'new'
           WHEN g.n > 40     THEN 'paid'
           WHEN g.n % 9 = 0  THEN 'cancelled'
           ELSE 'shipped'
       END
FROM g
JOIN c ON c.n = 1 + (g.n * 7) % 17;

-- 1 to 3 lines per order. Orders are numbered by date, products by name.
WITH o AS (
    SELECT order_id, ROW_NUMBER() OVER (ORDER BY ordered_at) AS n FROM dbo.orders
), p AS (
    SELECT product_id, price, ROW_NUMBER() OVER (ORDER BY name) AS n FROM dbo.products
)
INSERT INTO dbo.order_items (order_id, product_id, quantity, unit_price)
SELECT o.order_id, p.product_id, 1 + (o.n + k.k) % 3, p.price
FROM o
CROSS JOIN (VALUES (0), (1), (2)) AS k(k)
JOIN p ON p.n = 1 + (o.n + k.k * 4) % 15
WHERE k.k <= o.n % 3;
GO
EOFcat > db/sqlserver/02_seed.sql << 'EOF'
-- Sample data: same customers, products and relationships as the PostgreSQL version.

USE shop_demo;
GO

INSERT INTO dbo.customers (full_name, email, country, created_at) VALUES
    (N'Emma Johnson',    N'emma.johnson@example.com',    N'USA',       '2025-03-12T00:00:00+00:00'),
    (N'Liam Smith',      N'liam.smith@example.com',      N'Canada',    '2025-04-02T00:00:00+00:00'),
    (N'Olivia Brown',    N'olivia.brown@example.com',    N'UK',        '2025-04-18T00:00:00+00:00'),
    (N'Noah Davis',      N'noah.davis@example.com',      N'USA',       '2025-05-07T00:00:00+00:00'),
    (N'Sophia Martin',   N'sophia.martin@example.com',   N'France',    '2025-05-21T00:00:00+00:00'),
    (N'Lucas Fischer',   N'lucas.fischer@example.com',   N'Germany',   '2025-06-03T00:00:00+00:00'),
    (N'Mia Rossi',       N'mia.rossi@example.com',       N'Italy',     '2025-06-15T00:00:00+00:00'),
    (N'Ethan Wilson',    N'ethan.wilson@example.com',    N'Australia', '2025-07-01T00:00:00+00:00'),
    (N'Ava Garcia',      N'ava.garcia@example.com',      N'Spain',     '2025-07-19T00:00:00+00:00'),
    (N'Mason Clark',     N'mason.clark@example.com',     N'USA',       '2025-08-04T00:00:00+00:00'),
    (N'Isabella Lopez',  N'isabella.lopez@example.com',  N'Mexico',    '2025-08-22T00:00:00+00:00'),
    (N'Logan Walker',    N'logan.walker@example.com',    N'Canada',    '2025-09-09T00:00:00+00:00'),
    (N'Charlotte Hall',  N'charlotte.hall@example.com',  N'UK',        '2025-09-27T00:00:00+00:00'),
    (N'Elijah Young',    N'elijah.young@example.com',    N'USA',       '2025-10-11T00:00:00+00:00'),
    (N'Amelia King',     N'amelia.king@example.com',     N'Ireland',   '2025-10-30T00:00:00+00:00'),
    (N'James Wright',    N'james.wright@example.com',    N'UK',        '2025-11-14T00:00:00+00:00'),
    (N'Harper Scott',    N'harper.scott@example.com',    N'Canada',    '2025-12-02T00:00:00+00:00'),
    (N'Benjamin Green',  N'benjamin.green@example.com',  N'USA',       '2026-01-20T00:00:00+00:00'),
    (N'Evelyn Adams',    N'evelyn.adams@example.com',    N'Australia', '2026-02-08T00:00:00+00:00'),
    (N'Henry Baker',     N'henry.baker@example.com',     N'Germany',   '2026-03-01T00:00:00+00:00');

INSERT INTO dbo.products (name, category, price) VALUES
    (N'Wireless Mouse',                        N'Electronics',  24.99),
    (N'Mechanical Keyboard',                   N'Electronics',  89.00),
    (N'USB-C Hub',                             N'Electronics',  39.50),
    (N'27-inch Monitor',                       N'Electronics', 279.00),
    (N'Noise-Cancelling Headphones',           N'Electronics', 199.00),
    (N'Laptop Stand',                          N'Office',       45.00),
    (N'Desk Lamp',                             N'Home',         32.00),
    (N'Office Chair',                          N'Office',      249.00),
    (N'Notebook A5',                           N'Office',        6.50),
    (N'Gel Pens (10 pack)',                    N'Office',        9.90),
    (N'Coffee Mug',                            N'Home',         12.00),
    (N'Clean Code',                            N'Books',        37.99),
    (N'The Pragmatic Programmer',              N'Books',        42.50),
    (N'Designing Data-Intensive Applications', N'Books',        49.90),
    (N'Water Bottle',                          N'Home',         18.00);

-- 50 orders; customers are numbered by signup date, the 3 newest have no orders.
WITH g AS (
    SELECT TOP (50) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects
), c AS (
    SELECT customer_id, ROW_NUMBER() OVER (ORDER BY created_at) AS n
    FROM dbo.customers
)
INSERT INTO dbo.orders (customer_id, ordered_at, status)
SELECT c.customer_id,
       DATEADD(hour, g.n * 149, CAST('2026-01-03T10:00:00+00:00' AS datetimeoffset)),
       CASE
           WHEN g.n > 45     THEN 'new'
           WHEN g.n > 40     THEN 'paid'
           WHEN g.n % 9 = 0  THEN 'cancelled'
           ELSE 'shipped'
       END
FROM g
JOIN c ON c.n = 1 + (g.n * 7) % 17;

-- 1 to 3 lines per order. Orders are numbered by date, products by name.
WITH o AS (
    SELECT order_id, ROW_NUMBER() OVER (ORDER BY ordered_at) AS n FROM dbo.orders
), p AS (
    SELECT product_id, price, ROW_NUMBER() OVER (ORDER BY name) AS n FROM dbo.products
)
INSERT INTO dbo.order_items (order_id, product_id, quantity, unit_price)
SELECT o.order_id, p.product_id, 1 + (o.n + k.k) % 3, p.price
FROM o
CROSS JOIN (VALUES (0), (1), (2)) AS k(k)
JOIN p ON p.n = 1 + (o.n + k.k * 4) % 15
WHERE k.k <= o.n % 3;
GO
