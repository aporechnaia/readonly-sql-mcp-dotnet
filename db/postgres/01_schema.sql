-- Sample "shop" schema for readonly-sql-mcp-dotnet.
-- Requires PostgreSQL 13+ (gen_random_uuid). Safe to re-run.

DROP TABLE IF EXISTS order_items, orders, products, customers;

CREATE TABLE customers (
    customer_id  uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
    full_name    text        NOT NULL,
    email        text        NOT NULL UNIQUE,
    country      text        NOT NULL,
    created_at   timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE products (
    product_id   uuid           PRIMARY KEY DEFAULT gen_random_uuid(),
    name         text           NOT NULL UNIQUE,
    category     text           NOT NULL,
    price        numeric(10, 2) NOT NULL CHECK (price > 0)
);

CREATE TABLE orders (
    order_id     uuid        PRIMARY KEY DEFAULT gen_random_uuid(),
    customer_id  uuid        NOT NULL REFERENCES customers (customer_id),
    ordered_at   timestamptz NOT NULL,
    status       text        NOT NULL CHECK (status IN ('new', 'paid', 'shipped', 'cancelled'))
);

CREATE TABLE order_items (
    order_id     uuid           NOT NULL REFERENCES orders (order_id) ON DELETE CASCADE,
    product_id   uuid           NOT NULL REFERENCES products (product_id),
    quantity     integer        NOT NULL CHECK (quantity > 0),
    unit_price   numeric(10, 2) NOT NULL,
    PRIMARY KEY (order_id, product_id)
);

COMMENT ON TABLE customers   IS 'Shop customers';
COMMENT ON TABLE products    IS 'Products available for sale';
COMMENT ON TABLE orders      IS 'Customer orders';
COMMENT ON TABLE order_items IS 'Order lines: which products and how many';
