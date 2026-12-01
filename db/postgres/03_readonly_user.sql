-- Read-only login used by the MCP server.
-- Run with: psql ... -v reader_password='...' -f 03_readonly_user.sql
-- The password is passed from outside, so it never lands in the repository.

SELECT 'CREATE ROLE mcp_reader LOGIN'
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'mcp_reader') \gexec

ALTER ROLE mcp_reader PASSWORD :'reader_password';

-- Every session of this role starts in read-only mode.
ALTER ROLE mcp_reader SET default_transaction_read_only = on;

-- Nobody but the owner may create objects in the public schema.
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

GRANT CONNECT ON DATABASE shop_demo TO mcp_reader;
GRANT USAGE ON SCHEMA public TO mcp_reader;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO mcp_reader;

-- Tables created later in this schema are readable too.
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT ON TABLES TO mcp_reader;
