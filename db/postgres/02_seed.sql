-- Sample data. UUIDs differ on every run, but the relationships
-- (who ordered what) are deterministic and identical for everyone.

INSERT INTO customers (full_name, email, country, created_at) VALUES
    ('Emma Johnson',    'emma.johnson@example.com',    'USA',       '2025-03-12'),
    ('Liam Smith',      'liam.smith@example.com',      'Canada',    '2025-04-02'),
    ('Olivia Brown',    'olivia.brown@example.com',    'UK',        '2025-04-18'),
    ('Noah Davis',      'noah.davis@example.com',      'USA',       '2025-05-07'),
    ('Sophia Martin',   'sophia.martin@example.com',   'France',    '2025-05-21'),
    ('Lucas Fischer',   'lucas.fischer@example.com',   'Germany',   '2025-06-03'),
    ('Mia Rossi',       'mia.rossi@example.com',       'Italy',     '2025-06-15'),
    ('Ethan Wilson',    'ethan.wilson@example.com',    'Australia', '2025-07-01'),
    ('Ava Garcia',      'ava.garcia@example.com',      'Spain',     '2025-07-19'),
    ('Mason Clark',     'mason.clark@example.com',     'USA',       '2025-08-04'),
    ('Isabella Lopez',  'isabella.lopez@example.com',  'Mexico',    '2025-08-22'),
    ('Logan Walker',    'logan.walker@example.com',    'Canada',    '2025-09-09'),
    ('Charlotte Hall',  'charlotte.hall@example.com',  'UK',        '2025-09-27'),
    ('Elijah Young',    'elijah.young@example.com',    'USA',       '2025-10-11'),
    ('Amelia King',     'amelia.king@example.com',     'Ireland',   '2025-10-30'),
    ('James Wright',    'james.wright@example.com',    'UK',        '2025-11-14'),
    ('Harper Scott',    'harper.scott@example.com',    'Canada',    '2025-12-02'),
    ('Benjamin Green',  'benjamin.green@example.com',  'USA',       '2026-01-20'),
    ('Evelyn Adams',    'evelyn.adams@example.com',    'Australia', '2026-02-08'),
    ('Henry Baker',     'henry.baker@example.com',     'Germany',   '2026-03-01');

INSERT INTO products (name, category, price) VALUES
    ('Wireless Mouse',                        'Electronics',  24.99),
    ('Mechanical Keyboard',                   'Electronics',  89.00),
    ('USB-C Hub',                             'Electronics',  39.50),
    ('27-inch Monitor',                       'Electronics', 279.00),
    ('Noise-Cancelling Headphones',           'Electronics', 199.00),
    ('Laptop Stand',                          'Office',       45.00),
    ('Desk Lamp',                             'Home',         32.00),
    ('Office Chair',                          'Office',      249.00),
    ('Notebook A5',                           'Office',        6.50),
    ('Gel Pens (10 pack)',                    'Office',        9.90),
    ('Coffee Mug',                            'Home',         12.00),
    ('Clean Code',                            'Books',        37.99),
    ('The Pragmatic Programmer',              'Books',        42.50),
    ('Designing Data-Intensive Applications', 'Books',        49.90),
    ('Water Bottle',                          'Home',         18.00);

-- 50 orders spread over 2026. Customers are numbered by signup date;
-- the 3 newest customers (18-20) have no orders on purpose.
INSERT INTO orders (customer_id, ordered_at, status)
SELECT c.customer_id,
       timestamptz '2026-01-03 10:00+00' + g * interval '6 days 5 hours',
       CASE
           WHEN g > 45     THEN 'new'
           WHEN g > 40     THEN 'paid'
           WHEN g % 9 = 0  THEN 'cancelled'
           ELSE 'shipped'
       END
FROM generate_series(1, 50) AS g
JOIN (SELECT customer_id, row_number() OVER (ORDER BY created_at) AS n
      FROM customers) AS c
  ON c.n = 1 + (g * 7) % 17;

-- 1 to 3 lines per order. Orders are numbered by date, products by name;
-- the price is copied from the product at order time.
WITH o AS (
    SELECT order_id, row_number() OVER (ORDER BY ordered_at) AS n FROM orders
), p AS (
    SELECT product_id, price, row_number() OVER (ORDER BY name) AS n FROM products
)
INSERT INTO order_items (order_id, product_id, quantity, unit_price)
SELECT o.order_id, p.product_id, 1 + (o.n + k) % 3, p.price
FROM o
CROSS JOIN generate_series(0, 2) AS k
JOIN p ON p.n = 1 + (o.n + k * 4) % 15
WHERE k <= o.n % 3;
