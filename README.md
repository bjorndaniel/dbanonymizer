![Build and deploy ASP.Net Core app to Azure Web App - dbanonymizer](https://github.com/bjorndaniel/dbanonymizer/actions/workflows/main_anonymizer.yml/badge.svg)

# DB Anonymizer

DB Anonymizer is a web application that removes personal (GDPR-sensitive) information from a **Microsoft SQL Server** database. It replaces real values such as names, e-mail addresses, phone numbers and personal identity numbers with realistic random data.

Typical use: you copy a production database to a test or development environment and want data that looks real but no longer belongs to real people.

A published version is available at **https://anonymizer.azurewebsites.net**. It runs on Azure's free tier, so the first load after a quiet period can take a few seconds while the app wakes up.

Random person data is generated locally with [Bogus](https://github.com/bchavez/Bogus), so no external service is called and there is no limit on the number of rows. Personal numbers come from Skatteverket's official list of test personal numbers, so they are valid but never belong to a real person.

---

## Table of contents

- [How it works](#how-it-works)
- [Before you start](#before-you-start)
- [Using the application](#using-the-application)
  - [1. Connect to the database](#1-connect-to-the-database)
  - [2. Pick a table and a column](#2-pick-a-table-and-a-column)
  - [3. Choose a replace type](#3-choose-a-replace-type)
  - [4. Preview the result (optional)](#4-preview-the-result-optional)
  - [5. Add the column to the replace list](#5-add-the-column-to-the-replace-list)
  - [6. Keep specific values (optional)](#6-keep-specific-values-optional)
  - [7. Execute](#7-execute)
- [Replace types](#replace-types)
- [Saving and loading configurations](#saving-and-loading-configurations)
- [Requirements and limitations](#requirements-and-limitations)
- [Running locally](#running-locally)
- [Running the tests](#running-the-tests)
- [Project structure](#project-structure)
- [Deployment](#deployment)
- [License](#license)

---

## How it works

1. You connect with a SQL Server connection string.
2. You build a **replace list**: a set of `table + column + replace type` entries, for example `dbo.Customers.Email → Email`.
3. When you click **Execute**, the application first checks the list against the database without changing anything: which tables and how many rows it will touch, which entries can't run, and anything else worth knowing (see [7. Execute](#7-execute)). You confirm by typing the database name.
4. Then it:
   - starts **one transaction** for the whole run,
   - for each table: locks it, counts its rows, generates one random person per row and bulk copies them into a temporary table,
   - updates the table with **one set-based `UPDATE`** that numbers the rows and joins them to the generated people,
   - commits when every table is done.

Every row gets its own random value, so the data stays varied. It is not one placeholder repeated everywhere. Generated e-mail addresses, usernames and personal numbers are unique, so they work with unique indexes.

Columns in the same table get their values from the same random person for each row, even when they have different *values to keep*. So if you anonymize `FirstName`, `LastName` and `Email` in one table, a row becomes `Emma`, `Johnson` and `emma.johnson17@example.com`, not three unrelated people.

Because rows are matched by number rather than by primary key, tables without a primary key, or with a composite one, work too.

---

## Before you start

> ⚠️ **The changes cannot be undone once committed.** Execute overwrites data in place. All updates run in a single transaction, so if something fails, everything is rolled back and the database is left as it was. Once the run succeeds, the original values are gone. **Always run it on a copy of your database and take a backup first.** Never point it at production.

> 🔒 **About the hosted version:** DB Anonymizer is a Blazor Server app, so your connection string and your data go to the server running the app. With the hosted version at anonymizer.azurewebsites.net, the database must also be reachable from that server over the internet. For sensitive databases, [run the application locally](#running-locally) instead.
>
> Because the hosted version is shared by everyone, it only accepts SQL logins (no Windows or managed-identity authentication) to public internet addresses (no `localhost`, LocalDB or private networks), shows only general connection errors, runs at most 2 anonymizations at a time and at most 1 000 000 rows per run. None of these limits apply when you run it locally; see [Settings](#settings).

You will need:

- A Microsoft SQL Server database (on-premises, in a container, or Azure SQL).
- A login with permission to `SELECT` and `UPDATE` the target tables, to read `INFORMATION_SCHEMA` and to create temporary tables (any login can).

---

## Using the application

The screen has four panels from left to right: **Tables**, **Columns**, **Replace settings** and **Selected** (the replace list). The buttons at the top are **Connect**, **Execute**, **Save config** and **Load config**. The latest status message appears under the top row and in the footer. Open **Messages** under the status line to see all messages from this session, including warnings about skipped columns.

### 1. Connect to the database

Paste a SQL Server connection string into the **Connection string** field. The field is masked like a password. For example:

```
Data Source=localhost;Initial Catalog=MyDatabase;User ID=sa;Password=YourPassword;TrustServerCertificate=True;
```

Then click **Connect** or press **Enter**. The status line shows `Connecting...` and then `Connected to <database> on <server>`, and every base table appears in the **Tables** panel as `schema.table` (for example `dbo.Customers`). The database and server you are connected to stay visible under the buttons.

Everything you do afterwards, including **Execute**, uses the connection you connected with, never whatever is in the text box. If you change the connection string, **Execute** is disabled until you press **Connect** again.

> Tip: Recent versions of `Microsoft.Data.SqlClient` encrypt connections by default. If you connect to a local server with a self-signed certificate, add `TrustServerCertificate=True;` to your connection string.

### 2. Pick a table and a column

- Click a table in the **Tables** panel (or Tab to it and press Enter). It is highlighted and its columns are listed in the **Columns** panel.
- Click the column you want to anonymize. It is highlighted and shown under **Selected column** in the Replace settings panel.
- Each column shows its data type, for example `nvarchar(50)`. Columns that can't be anonymized (non-text and computed columns) are shown in italics, and the **+** button stays disabled for them.

Each panel has a filter box for large databases:

- Type part of a name and press **Enter** to filter the list. The filter ignores case.
- To see the full list again, clear the filter box and press **Enter**.
- The column filter stays active when you pick another table, so it is easy to find, say, every `Email` column.

### 3. Choose a replace type

In **Replace settings**, open the **Select replace type** dropdown and pick the kind of data to generate. The choice is shown under **Selected replace type**. See [Replace types](#replace-types) for what each option produces.

By default, rows where the column is `NULL` or empty keep that value, so optional fields stay optional. Tick **Also fill empty (NULL) values** before adding the column if you want those rows to get a generated value too. Entries with this option show `+empty` in the **Selected** panel.

### 4. Preview the result (optional)

Click the blue **shuffle** button (*Show example for column*) to compare data before and after. This works with any column type:

- **Before** shows the first non-empty value currently in the selected column. Binary values (`image`, `varbinary`) are shown as hex, and spatial values as text.
- **After** shows a randomly generated value of the selected replace type.

Use the preview to check that you picked the right column and replace type. It does not change anything in the database.

### 5. Add the column to the replace list

Click the green **+** button (*Add to replace list*). The column appears in the **Selected** panel as:

```
ColumnName (schema.Table) <icon or abbreviation for the replace type>
```

Repeat steps 2–5 for every column you want to anonymize. The columns can be in any number of tables.

- Each `table + column` pair can only be added once. Adding it again does nothing.
- To change the replace type for a column, remove it and add it again.
- To **remove** an entry, click it in the **Selected** panel, then click the yellow **−** button (*Remove from replace list*).

The **+** and shuffle buttons only become active once you have selected a column **and** a replace type.

### 6. Keep specific values (optional)

Sometimes certain rows should not be anonymized, such as a shared test account or an internal service user. To exclude them:

1. Click the entry in the **Selected** panel.
2. Click the white **ban** button (*Add values to keep*).
3. In the dialog, click **Add value** to add a row, then type the exact value to keep, for example `admin@mycompany.com`.
4. Add as many values as you need. Use **Remove** next to a value to remove it.
5. Click **Save**.

Rows where the column **exactly** matches one of these values are skipped when you execute. Empty rows are ignored. **Cancel** closes the dialog and throws away your changes.

### 7. Execute

When the replace list is complete:

1. Consider clicking **Save config** first (see below), so you can run the same setup again later.
2. Click the red **Execute** button.
3. The application checks the list against the database, without changing anything, and shows a confirmation with:
   - the server and database that will be changed,
   - every table, its row count and the columns that will be anonymized,
   - **skipped** entries: entries that can't run, so the real data in those columns stays. Reasons are a missing table or column (for example after a rename), a non-text or computed column, a table with a row-level security policy (it could hide rows from the update) or a memory-optimized table,
   - warnings, for example values that will be cut to the column length, and places where old values survive: the history table of a system-versioned (temporal) table, change data capture, and triggers that may copy old values to audit tables.
4. Type the **database name** to confirm. Anything else, or Cancel, changes nothing.

While a run is in progress, **Execute**, **Connect**, **Save config** and **Load config** are disabled. A loading animation is shown, and progress messages such as `Generating 1200 values for dbo.Customers...` and `Anonymized FirstName, Email in dbo.Customers (1200 rows).` appear in the status line and under **Messages**. When it is done, you will see `Finished database replacements.`, and the entries that ran are removed from the replace list. Skipped entries stay in the list, so you can fix or remove them.

- If an error occurs, all changes are rolled back, you will see `An error occurred, all changes were rolled back: <error>`, and your replace list is kept so you can fix the problem and try again.
- In the rare case that the final commit itself fails (for example because the connection drops at that moment), you will see `The commit failed: ... The changes may or may not have been saved.` Check the database before you run again.
- If you close the page while a run is in progress, the run is cancelled and rolled back.

Each table is updated with a single statement, so even large tables are fast. The update itself has no timeout.

---

## Replace types

| Replace type | Badge in list | Example output | Notes |
|---|---|---|---|
| **Email** | ✉ envelope icon | `emma.johnson17@example.com` | Always uses the reserved `@example.com` domain, so mail can never reach anyone. Lower-case ASCII. The number makes every address in a run unique. |
| **First and last name** | `F&L` | `Emma Johnson` | Separated by a space |
| **First name** | `F` | `Emma` | |
| **Last name** | `L` | `Johnson` | |
| **Personal number (yyyymmdd-xxxx)** | 💳 card icon | `19300101-6595` | Taken from [Skatteverket's official test personal numbers](https://skatteverket.entryscape.net/rowstore/dataset/b4de7df7-63c0-4e7e-bb59-1f156a591763) (birth years 1930–2019, about 31 800 numbers). They have a valid check digit, so applications that validate them accept them, but they are never assigned to real people. They are unique within a run until the list runs out (only columns that use personal numbers use up the list); after that they repeat, and you will see a warning about it. |
| **Phonenumber** | ☎ phone icon | `(473) 555-0142` | North American numbers in the 555-0100 to 555-0199 range, which is reserved for fictional use, so they can't reach a real person. Not unique. |
| **Username** | 👤 person icon | `emma_johnson17` | Lower-case ASCII. The number makes every username in a run unique. |
| **Firstname.Lastname** | `F.L` | `Emma.Johnson` | Handy for login names or display names |

Names are English-locale names from Bogus. E-mail addresses and usernames are always plain ASCII.

If a column is shorter than the generated value, the value is cut to fit, and you get a message about it before the run. Cut e-mail addresses or usernames may no longer be unique.

---

## Saving and loading configurations

Setting up the replace list for a large database takes time, so you can save it and reuse it.

**Save config**

1. Build your replace list (including any values to keep).
2. Click **Save config**.
3. Enter a **Config name**. The dialog shows the JSON that will be stored. Saving with the name of an existing config replaces that config.
4. Click **Save**.

**Load config**

- Click **Load config** and choose a saved configuration from the dropdown. It **replaces** the current replace list. Changes you make afterwards, or running Execute, do not change the saved config.
- Saved configs appear in the dropdown as soon as you save them. You don't need to reload the page.
- To delete a saved config, click the trash icon next to it in the dropdown and confirm.
- Connect to the database first, so the application can run the replacements.

**Where configs are stored**

- Configurations are stored in your **browser's local storage** under the key `DBAnonymizerConfigs`. They are tied to that browser and that site. They are not stored on the server and are not shared between machines.
- The **connection string is never saved**, only the table/column/replace-type list and values to keep.
- All saved configs together can take up to 256 KB. If saving would go over that, you get a message; delete some configs or use fewer values to keep.
- If the stored data is damaged (for example edited by hand), the page shows a message instead of failing, and the next save replaces it.

A saved config looks like this:

```json
{
  "Name": "Test environment",
  "ReplaceObjects": [
    {
      "TableName": "dbo.Customers",
      "ColumnName": "Email",
      "ReplaceType": "Email",
      "ReplaceEmptyValues": false,
      "ValuesToKeep": [ { "Value": "admin@mycompany.com" } ]
    },
    {
      "TableName": "dbo.Customers",
      "ColumnName": "FullName",
      "ReplaceType": "First and last name",
      "ReplaceEmptyValues": true,
      "ValuesToKeep": []
    }
  ]
}
```

Configs saved before `ReplaceEmptyValues` existed load with it set to `false`, so empty values are kept.

---

## Requirements and limitations

Check these before running against your database:

- **SQL Server 2016 or later, or Azure SQL.** The app uses `Microsoft.Data.SqlClient`. Other database engines are not supported.
- **Any table works**, with or without a primary key.
- **Only text columns** (`char`, `varchar`, `nchar`, `nvarchar`, `text`, `ntext`) can be anonymized. Other columns, and computed columns, are skipped with a message.
- **Column length:** values longer than the column are cut to fit. A personal number needs 13 characters.
- **NULL and empty values are kept** unless you tick *Also fill empty (NULL) values*.
- **Values to keep** must match exactly. The comparison follows the column's collation, which is usually case-insensitive.
- **Table and column names are matched exactly**, so case-sensitive databases work. A saved config with different casing still works when the name is unambiguous.
- **Tables with row-level security** and **memory-optimized tables** are skipped. A security policy can hide rows from the update, which would leave real data behind. Note that the check only sees policies your login is allowed to see.
- **Triggers and constraints** on the target tables run as usual. A failing constraint rolls back the whole run.
- **Old values can survive elsewhere.** System-versioned (temporal) tables keep the old values in their history table, and audit triggers, change data capture and backups may hold copies too. The confirmation warns about temporal tables, change data capture and triggers on the target tables; clean those up separately.
- **The same value gets different fake values in different tables.** If `Users.Email` and `Orders.Email` hold the same address, they get two unrelated addresses.
- **One big transaction, with table locks.** Each table is locked exclusively from the moment it is processed until the run finishes. On very large tables the transaction can grow the transaction log. Run it when nobody else is using the database.

---

## Running locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (version `10.0.100` or a later 10.0 feature band, see `global.json`)
- Optional: Visual Studio 2022, VS Code or Rider

### Run

```bash
git clone https://github.com/bjorndaniel/dbanonymizer.git
cd dbanonymizer
dotnet run --project src/DBAnonymizer.csproj
```

Then open **https://localhost:5001** (or http://localhost:5000) in your browser. `dotnet run` uses the *DBAnonymizer* launch profile, which sets `ASPNETCORE_ENVIRONMENT=Development`.

You can also open `src/DBAnonymizer.sln` in Visual Studio and press **F5**. Both the *DBAnonymizer* and *IIS Express* launch profiles are configured in `src/Properties/launchSettings.json`.

### Settings

The `Anonymizer` section in `appsettings.json` controls the protections for a shared, public server:

| Setting | `appsettings.json` (hosted) | `appsettings.Development.json` | Meaning |
|---|---|---|---|
| `RestrictConnections` | `true` | `false` | Only SQL logins to public addresses, no Windows, managed-identity or service-principal authentication, `AttachDBFilename` or failover partners, and general connection errors. |
| `MaxConcurrentRuns` | `2` | `0` | How many runs may execute at once on the server. `0` means no limit. |
| `MaxRowsPerRun` | `1000000` | `0` | The most rows one run may touch. `0` means no limit. |

How `RestrictConnections` checks the server: the server name is looked up once, every address it resolves to must be public, and the app then connects to that checked address (the certificate is still validated against the name). So a DNS server can't answer the check with a public address and the actual connection with an internal one (DNS rebinding). Azure SQL names (`*.database.windows.net` and the other Azure clouds) are the exception and are connected to by name, because Microsoft controls their DNS and the Azure SQL gateway needs the name to route the login.

What it can't prevent: a SQL server that the app connects to can tell the client to reconnect somewhere else (TDS routing, which Azure SQL uses), and SqlClient follows that. A malicious server could use it to make the app open a connection to an internal address. Treat the connection checks as one layer, and keep the hosted web app without access to internal networks (no VNet integration) and without a managed identity.

`dotnet run` and Visual Studio use the Development settings, so there are no limits locally.

Outside Development, the page shows a warning that names each protection that is switched off. Nothing is blocked and the app starts as usual. If you self-host on a private network and switched them off on purpose, you can ignore the warning.

Entra ID sign-in modes (such as `ActiveDirectoryServicePrincipal`) need the `Microsoft.Data.SqlClient.Extensions.Azure` package, which this build does not include.

Every response also gets security headers: a Content-Security-Policy that only allows scripts from the app itself (no inline or third-party scripts) and forbids framing, plus `X-Content-Type-Options`, `X-Frame-Options` and `Referrer-Policy`. If you add a script, put it in a file under `wwwroot/js`. If you publish the app and run it yourself (for example inside your own network), you can switch them off with environment variables, such as `Anonymizer__RestrictConnections=false`.

### Try it with a throwaway SQL Server

If you have Docker, you can start a disposable SQL Server to experiment with:

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=Your_password123" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
```

Connection string:

```
Data Source=localhost,1433;Initial Catalog=master;User ID=sa;Password=Your_password123;TrustServerCertificate=True;
```

### Build for release

```bash
dotnet publish src/DBAnonymizer.csproj -c Release -o ./published
```

---

## Running the tests

```bash
dotnet test --project tests/DBAnonymizer.Tests
```

The unit tests need nothing else. The integration tests run the anonymizer against a real SQL Server:

- On Windows they use **LocalDB** (`(localdb)\MSSQLLocalDB`, installed with Visual Studio) when it is available, and are skipped otherwise.
- To use another server, set `DBANONYMIZER_TEST_SQL` to a connection string. The tests then fail, rather than skip, if the server can't be reached. For example, with the Docker container above:

```bash
DBANONYMIZER_TEST_SQL="Server=localhost,1433;User ID=sa;Password=Your_password123;TrustServerCertificate=True" dotnet test --project tests/DBAnonymizer.Tests
```

Each run creates a few temporary databases (named `DBAnonymizerTests_<guid>`) and drops them afterwards, on LocalDB and on `DBANONYMIZER_TEST_SQL` alike. A run that is killed before it finishes can leave its databases and files behind.

Old leftovers are not removed by the tests. To delete them once, run this while **no tests are running**. It drops every matching database on the server named by `-S`, so use it only on a server kept for these tests: LocalDB, or the `DBANONYMIZER_TEST_SQL` server (for the Docker container above, replace `-S` and `-E` with `-S localhost,1433 -U sa -P <password>`):

```bash
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "DECLARE @sql nvarchar(max) = N''; SELECT @sql += N'ALTER DATABASE ' + QUOTENAME(name) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(name) + N';' FROM sys.databases WHERE name LIKE N'DBAnonymizerTests[_]%'; EXEC sp_executesql @sql;"
```

The GitHub Actions workflow runs all tests against a SQL Server service container before deploying.

---

## Project structure

```
src/
├── Pages/
│   ├── Index.razor              # The main (and only) page: UI and interaction logic
│   └── _Host.cshtml             # Host page (scripts are in wwwroot/js)
├── Components/
│   ├── ProtectionsWarning.razor # Warning banner when hosted protections are off
│   ├── SaveModal.razor          # "Save config" dialog
│   └── ItemsToKeepModal.razor   # "Values to keep" dialog
├── Data/
│   ├── AnonymizerService.cs     # DB access: schema lookup, preview, bulk copy, running the updates
│   ├── ReplacePlan.cs           # Checks the replace list against the schema, builds the SQL
│   ├── ConnectionGuard.cs       # Connection string rules for the hosted version
│   ├── AnonymizerOptions.cs     # Settings, and the limit on concurrent runs
│   ├── ProtectionCheck.cs       # Which hosted protections are switched off
│   ├── FakePersonGenerator.cs   # Random people (Bogus), unique e-mails/usernames
│   ├── TestPersonalNumbers.txt  # Skatteverket's test personal numbers (embedded resource)
│   ├── ReplaceTypes.cs          # The replace types and their values
│   ├── ColumnInfo.cs            # Column name, type and length
│   ├── ReplaceObject.cs         # Replace list entry + values to keep, SQL quoting helpers
│   ├── SaveConfig.cs            # Saved configuration models and ConfigStore (local storage)
│   └── MessageService.cs        # Status messages to the UI (one per user session)
├── Shared/MainLayout.razor      # Layout and footer status line
├── Startup.cs / Program.cs      # ASP.NET Core / Blazor Server setup
└── wwwroot/                     # Bootstrap, icons, CSS, JS
tests/
└── DBAnonymizer.Tests/          # xUnit unit tests, SQL Server integration tests, bUnit page tests
```

**Tech stack:** .NET 10 / ASP.NET Core 10, Blazor Server, Bootstrap 4 (CSS 4.0, JS 4.6.2), jQuery 3.7.1 slim (served from the app, no CDN), Open Iconic, site icons from bjorndaniel.se (vendored in `src/wwwroot`), [Blazored.Modal](https://github.com/Blazored/Modal), [Blazored.LocalStorage](https://github.com/Blazored/LocalStorage), [BlazorSize](https://github.com/EdCharbeneau/BlazorSize), [Bogus](https://github.com/bchavez/Bogus), Microsoft.Data.SqlClient, xUnit v3, bUnit.

---

## Deployment

Every push to `main` runs the GitHub Actions workflow [`.github/workflows/main_anonymizer.yml`](.github/workflows/main_anonymizer.yml). It builds the app, runs the tests against a SQL Server container, and publishes the app with .NET 10 and deploys it to the Azure Web App `anonymizer`, using the publish profile stored in the `AZUREAPPSERVICE_PUBLISHPROFILE` repository secret. You can also start it manually with *workflow_dispatch*.

The Azure setup:

| Resource | Value |
|---|---|
| Resource group | `rg-dbanonymizer` (West Europe) |
| App Service plan | `plan-dbanonymizer`, Linux, Free (F1) |
| Web app | `anonymizer`, runtime `DOTNETCORE\|10.0` |
| Settings | WebSockets on (needed by Blazor Server), session affinity on, HTTPS only, TLS 1.2+, FTP disabled |

The app is published framework-dependent, so the web app's runtime stack must match the target framework (currently **.NET 10**). If you upgrade the app later, change the stack too, either in the Azure portal or with:

```bash
az webapp config set -g rg-dbanonymizer -n anonymizer --linux-fx-version "DOTNETCORE|10.0"
```

If the publish profile is reset, store the new one in the secret with:

```bash
az webapp deployment list-publishing-profiles -g rg-dbanonymizer -n anonymizer --xml | gh secret set AZUREAPPSERVICE_PUBLISHPROFILE --repo bjorndaniel/dbanonymizer
```

---

## License

See [LICENSE](LICENSE).
