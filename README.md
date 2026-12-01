# readonly-sql-mcp-dotnet

![Tests](https://github.com/aporechnaia/readonly-sql-mcp-dotnet/actions/workflows/tests.yml/badge.svg)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![MCP](https://img.shields.io/badge/MCP-server-black)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-13%2B-336791)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2016%2B-CC2927)
![License: MIT](https://img.shields.io/badge/license-MIT-green)

An MCP server in C# that lets Claude answer questions about your business data in **PostgreSQL** or **SQL Server** — **safely**.
Claude can explore tables and run SQL queries, but it **cannot change anything**:
every query is read-only, time-limited and size-limited.

![Demo: Claude queries the database, and a DELETE is rejected by the server](docs/images/demo.gif)

## Why

Teams want to ask *"Who are our top customers?"* in plain English instead of waiting for a report.
Connecting an AI assistant straight to a production database is risky.
This server is the safe layer in between: the model gets exactly the access it needs to read data, and nothing more.

## How it works

```mermaid
flowchart LR
    C["Claude Desktop<br/>(or any MCP client)"] -->|"MCP over stdio"| T

    subgraph S["readonly-sql-mcp · C# / .NET 10"]
        direction TB
        T["Tools<br/>list_tables · describe_table · run_query"] --> G["Safety checks<br/>one read-only statement<br/>time limit · row limit"]
    end

    G --> R["Database login mcp_reader<br/>read permissions only"]
    R --> DB[("PostgreSQL<br/>or SQL Server")]
```

The server exposes three tools to the model:

| Tool | What it does |
| --- | --- |
| `list_tables` | Lists the tables and views the server can read, and names the database engine |
| `describe_table` | Shows columns, types, primary keys and foreign key references |
| `run_query` | Runs one read-only SQL query and returns the result as a table |

The tools work with a database-agnostic `IDatabaseProvider`, so the same tools serve both engines.

## Safety by design

Protection is layered, so a single mistake does not open write access.

| Layer | What it stops |
| --- | --- |
| Exactly one read-only statement per call | `INSERT`, `UPDATE`, `DELETE`, schema changes, tricks like `SELECT 1; DELETE ...` |
| A transaction that is never committed | Any change that slips through is rolled back |
| Time limit | Runaway queries |
| Row limit with an explicit "truncated" note | Huge results flooding the model |
| A database login with read permissions only | Anything the code might miss |
| Unreadable tables reported as "not found" | Discovering tables the login cannot access |

Each engine needs its own approach:

| Protection | PostgreSQL | SQL Server |
| --- | --- | --- |
| One statement per call | Enforced by PostgreSQL itself: the text is sent as a single prepared statement (Npgsql raw SQL mode) | Checked with Microsoft's T-SQL parser (ScriptDom): exactly one `SELECT`, no `SELECT ... INTO`. T-SQL allows statements without semicolons, so text search would not be safe |
| Read-only execution | `READ ONLY` transaction + role with read-only sessions | Parser check + transaction that is always rolled back |
| Time limit | `statement_timeout` on the server + client timeout | Client-side `CommandTimeout` (SQL Server has no per-statement server timeout) |
| Database permissions | `SELECT` on tables only | `db_datareader` role only |

Errors come back as MCP tool errors with a short, actionable message
(for example, *"Only read-only queries are allowed"* or *"Query timed out after 5 s"*),
so the model can fix its query instead of guessing.

The safety checks are covered by unit tests — see [Tests](#tests).

> On SQL Server, column default values are not shown by `describe_table`:
> reading them requires the `VIEW DEFINITION` permission, and the server deliberately runs with the minimum.

## Quick start

**Requirements:** .NET 10 SDK, PostgreSQL 13+ or SQL Server 2016+, Claude Desktop.
Optional: Node.js, to debug with [MCP Inspector](https://github.com/modelcontextprotocol/inspector).

```bash
git clone https://github.com/aporechnaia/readonly-sql-mcp-dotnet.git
cd readonly-sql-mcp-dotnet
```

### 1. Create the sample database

Both versions contain the same small shop (customers, products, orders, order items) and a read-only login `mcp_reader`.
The password is passed on the command line, so it never lands in the repository.

**PostgreSQL:**

```bash
psql -h localhost -U postgres -c "CREATE DATABASE shop_demo"
psql -h localhost -U postgres -d shop_demo -v ON_ERROR_STOP=1 -f db/postgres/01_schema.sql
psql -h localhost -U postgres -d shop_demo -v ON_ERROR_STOP=1 -f db/postgres/02_seed.sql
psql -h localhost -U postgres -d shop_demo -v ON_ERROR_STOP=1 \
     -v reader_password='choose-a-password' -f db/postgres/03_readonly_user.sql
```

**SQL Server** (mixed authentication mode must be enabled):

```bash
sqlcmd -S localhost -E -C -b -i db/sqlserver/01_schema.sql
sqlcmd -S localhost -E -C -b -i db/sqlserver/02_seed.sql
sqlcmd -S localhost -E -C -b -v ReaderPassword='Choose_a_Str0ng_password' -i db/sqlserver/03_readonly_user.sql
```

### 2. Build

```bash
dotnet publish src/ReadOnlySqlMcp -c Release -o ./publish
```

### 3. Connect Claude Desktop

Open the Claude Desktop config file
(`%APPDATA%\Claude\claude_desktop_config.json` on Windows,
`~/Library/Application Support/Claude/claude_desktop_config.json` on macOS;
Microsoft Store installs keep it under `%LOCALAPPDATA%\Packages\Claude_*`) and add one of the following.

**PostgreSQL:**

```json
{
  "mcpServers": {
    "shop-db": {
      "command": "dotnet",
      "args": ["C:/full/path/to/publish/ReadOnlySqlMcp.dll"],
      "env": {
        "ConnectionStrings__Postgres": "Host=localhost;Port=5432;Database=shop_demo;Username=mcp_reader;Password=choose-a-password"
      }
    }
  }
}
```

**SQL Server:**

```json
{
  "mcpServers": {
    "shop-db": {
      "command": "dotnet",
      "args": ["C:/full/path/to/publish/ReadOnlySqlMcp.dll"],
      "env": {
        "Mcp__Provider": "sqlserver",
        "ConnectionStrings__SqlServer": "Server=localhost;Database=shop_demo;User Id=mcp_reader;Password=Choose_a_Str0ng_password;TrustServerCertificate=True"
      }
    }
  }
}
```

Use the **absolute** path to the DLL. Restart Claude Desktop fully and ask:

- *What tables are in my shop database?*
- *Who are the top 3 customers by total spending?*
- *Which customers have never placed an order?*

### Local development

Keep settings in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) instead of environment variables:

```bash
cd src/ReadOnlySqlMcp
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=shop_demo;Username=mcp_reader;Password=..."
dotnet user-secrets set "ConnectionStrings:SqlServer" "Server=localhost;Database=shop_demo;User Id=mcp_reader;Password=...;TrustServerCertificate=True"
dotnet user-secrets set "Mcp:Provider" "sqlserver"   # omit to use PostgreSQL
```

Debug the tools in the browser with MCP Inspector:

```bash
dotnet build
npx @modelcontextprotocol/inspector dotnet "<absolute path>/src/ReadOnlySqlMcp/bin/Debug/net10.0/ReadOnlySqlMcp.dll"
```

### Tests

```bash
dotnet test
```

Unit tests need no database. They cover result formatting (culture-independent numbers and dates,
escaping, truncation) and the SQL Server statement check (statements without semicolons,
writes, `SELECT ... INTO`, `GO` batches, syntax errors).

## Configuration

All settings can be set as environment variables (or user secrets):

| Variable | Default | Meaning |
| --- | --- | --- |
| `Mcp__Provider` | `postgres` | Database engine: `postgres` or `sqlserver` |
| `ConnectionStrings__Postgres` | — | Required for PostgreSQL; use a read-only role |
| `ConnectionStrings__SqlServer` | — | Required for SQL Server; use a read-only login |
| `Mcp__QueryTimeoutSeconds` | `5` | Queries running longer are cancelled |
| `Mcp__MaxRows` | `100` | Maximum rows returned per query |
| `Mcp__MaxQueryLength` | `10000` | Longer query texts are rejected |

## Project structure

```
src/ReadOnlySqlMcp/
├── Program.cs              host, settings, logging to stderr, provider selection, MCP setup
├── QueryOptions.cs         safety limits
├── Providers/              IDatabaseProvider with PostgreSQL and SQL Server implementations
├── Services/               result formatting (Markdown tables)
└── Tools/                  the MCP tools Claude can call
tests/ReadOnlySqlMcp.Tests/ unit tests (xUnit), no database needed
db/postgres/                PostgreSQL sample database and read-only role
db/sqlserver/               SQL Server sample database and read-only login
```

## Roadmap

- [x] PostgreSQL support
- [x] Microsoft SQL Server support
- [x] Unit tests for result formatting and the T-SQL statement check

## Author

Built by **Anastasiia Porechnaia** — C# / .NET and SQL developer.
Need AI assistants connected to your data safely, or other .NET and database work?
[Message me on Upwork](https://www.upwork.com/freelancers/~01f81bf3fb21b07a2b).

## License

[MIT](LICENSE)