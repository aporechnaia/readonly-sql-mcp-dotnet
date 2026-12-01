-- Read-only login used by the MCP server.
-- Run with sqlcmd: -v ReaderPassword="..."  (the password never lands in the repository).
-- The password must meet the Windows password policy and must not contain a single quote.

USE master;
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'mcp_reader')
    CREATE LOGIN mcp_reader
        WITH PASSWORD = '$(ReaderPassword)', DEFAULT_DATABASE = shop_demo, CHECK_POLICY = ON;
ELSE
    ALTER LOGIN mcp_reader WITH PASSWORD = '$(ReaderPassword)';
GO

USE shop_demo;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'mcp_reader')
    CREATE USER mcp_reader FOR LOGIN mcp_reader;

-- db_datareader: SELECT on every table in this database, nothing else.
ALTER ROLE db_datareader ADD MEMBER mcp_reader;
GO
