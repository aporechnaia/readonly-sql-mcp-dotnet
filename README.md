# readonly-sql-mcp-dotnet

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![MCP](https://img.shields.io/badge/MCP-server-black)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-13%2B-336791)
![License: MIT](https://img.shields.io/badge/license-MIT-green)

An MCP server in C# that lets Claude answer questions about your business data — **safely**.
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
        T["Tools<br/>list_tables · describe_table · run_query"] --> G["Safety checks<br/>read-only transaction · one statement<br/>time limit · row limit"]
    end

    G --> R["Database role mcp_reader<br/>SELECT only"]
    R --> DB[("PostgreSQL")]
```

The server exposes three tools to the model:

| Tool | What it does |
| --- | --- |
| `list_tables` | Lists the tables and views the server can read |
| `describe_table` | Shows columns, types, primary keys and foreign key references |
| `run_query` | Runs one read-only SQL query and returns the result as a table |

## Safety by design

Protection is layered, so a single mistake does not open write access.

| Layer | Where | What it stops |
| --- | --- | --- |
| Read-only transaction, always rolled back | Server | `INSERT`, `UPDATE`, `DELETE`, schema changes |
| One statement per call, enforced by PostgreSQL itself | Database | Tricks like `SELECT 1; COMMIT; DELETE ...` |
| `statement_timeout` plus a client-side timeout | Database + server | Runaway queries |
| Row limit with an explicit "truncated" note | Server | Huge results flooding the model |
| `mcp_reader` role: `SELECT` only, read-only sessions | Database | Anything the code might miss |
| Unreadable tables reported as "not found" | Server | Discovering tables the user cannot access |

Errors come back as MCP tool errors with a short, actionable message
(for example, *"Only read-only queries are allowed"* or *"Query timed out after 5 s"*),
so the model can fix its query instead of guessing.

## Quick start

**Requirements:** .NET 10 SDK, PostgreSQL 13+, Claude Desktop.
Optional: Node.js, to debug with [MCP Inspector](https://github.com/modelcontextprotocol/inspector).

### 1. Create the sample database

```bash
git clone https://github.com/aporechnaia/readonly-sql-mcp-dotnet.git
cd readonly-sql-mcp-dotnet

psql -h localhost -U postgres -c "CREATE DATABASE shop_demo"
psql -h localhost -U postgres -d shop_demo -v ON_ERROR_STOP=1 -f db/postgres/01_schema.sql
psql -h localhost -U postgres -d shop_demo -v ON_ERROR_STOP=1 -f db/postgres/02_seed.sql
psql -h localhost -U postgres -d shop_demo -v ON_ERROR_STOP=1 \
     -v reader_password='choose-a-password' -f db/postgres/03_readonly_user.sql
```

This creates a small shop (customers, products, orders, order items) and the read-only role `mcp_reader`.
The password is passed on the command line, so it never lands in the repository.

### 2. Build

```bash
dotnet publish src/ReadOnlySqlMcp -c Release -o ./publish
```

### 3. Connect Claude Desktop

Open the Claude Desktop config file
(`%APPDATA%\Claude\claude_desktop_config.json` on Windows,
`~/Library/Application Support/Claude/claude_desktop_config.json` on macOS;
Microsoft Store installs keep it under `%LOCALAPPDATA%\Packages\Claude_*`) and add:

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

Use the **absolute** path to the DLL. Restart Claude Desktop fully and ask:

- *What tables are in my shop database?*
- *Who are the top 3 customers by total spending?*
- *Which customers have never placed an order?*

### Local development

Keep the connection string in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) instead of environment variables:

```bash
cd src/ReadOnlySqlMcp
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=shop_demo;Username=mcp_reader;Password=..."
```

Debug the tools in the browser with MCP Inspector:

```bash
dotnet build
npx @modelcontextprotocol/inspector dotnet "<absolute path>/src/ReadOnlySqlMcp/bin/Debug/net10.0/ReadOnlySqlMcp.dll"
```

## Configuration

All settings can be set as environment variables (or user secrets):

| Variable | Default | Meaning |
| --- | --- | --- |
| `ConnectionStrings__Postgres` | — (required) | Connection string; use a read-only role |
| `Mcp__QueryTimeoutSeconds` | `5` | Queries running longer are cancelled |
| `Mcp__MaxRows` | `100` | Maximum rows returned per query |
| `Mcp__MaxQueryLength` | `10000` | Longer query texts are rejected |

## Project structure

```
src/ReadOnlySqlMcp/
├── Program.cs              host, settings, logging to stderr, MCP setup
├── QueryOptions.cs         safety limits
├── Providers/              database access behind IDatabaseProvider
├── Services/               result formatting (Markdown tables)
└── Tools/                  the MCP tools Claude can call
db/postgres/                sample database and read-only role
```

## Roadmap

- [ ] Microsoft SQL Server support (a second `IDatabaseProvider`)
- [ ] Unit tests for result formatting and query checks

## Author

Built by **Anastasiia Porechnaia** — C# / .NET and SQL developer.
Need AI assistants connected to your data safely, or other .NET and database work?
[Message me on Upwork](https://www.upwork.com/freelancers/~01f81bf3fb21b07a2b).

## License

[MIT](LICENSE)