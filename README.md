![Build and deploy ASP.Net Core app to Azure Web App - dbanonymizer](https://github.com/bjorndaniel/dbanonymizer/actions/workflows/main_anonymizer.yml/badge.svg)

# DB Anonymizer

DB Anonymizer is a web application that removes personal (GDPR-sensitive) information from a **Microsoft SQL Server** database. It replaces real values such as names, e-mail addresses, phone numbers and personal identity numbers with realistic random data.

Typical use: you copy a production database to a test or development environment and want data that looks real but no longer belongs to real people.

A published version is available at **https://anonymizer.azurewebsites.net**. It runs on Azure's free tier, so the first load after a quiet period can take a few seconds while the app wakes up.

Random person data comes from the free [randomuser.me](https://randomuser.me/) API.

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
- [Project structure](#project-structure)
- [Deployment](#deployment)
- [License](#license)

---

## How it works

1. You connect with a SQL Server connection string.
2. You build a **replace list**: a set of `table + column + replace type` entries, for example `dbo.Customers.Email → Email`.
3. When you click **Execute**, the application:
   - counts the rows in every table on the list,
   - fetches enough random people from randomuser.me to cover the largest table (in batches of up to 5 000),
   - looks up the primary key of each table,
   - reads every row and builds one `UPDATE ... WHERE <primary key> = <value>` statement per row, using a new random person for each row,
   - runs all the statements against the database in batches, inside **one transaction**.

Every row gets its own random value, so the data stays varied. It is not one placeholder repeated everywhere.

Columns in the same table get their values from the same random person for each row. So if you anonymize `FirstName`, `LastName` and `Email` in one table, a row becomes `Emma`, `Johnson` and `emma.johnson@nomail.com`, not three unrelated people.

---

## Before you start

> ⚠️ **The changes cannot be undone once committed.** Execute overwrites data in place. All updates run in a single transaction, so if something fails, everything is rolled back and the database is left as it was. Once the run succeeds, the original values are gone. **Always run it on a copy of your database and take a backup first.** Never point it at production.

> 🔒 **About the hosted version:** DB Anonymizer is a Blazor Server app, so your connection string and your data go to the server running the app. With the hosted version at anonymizer.azurewebsites.net, the database must also be reachable from that server over the internet. For sensitive databases, [run the application locally](#running-locally) instead.

You will need:

- A Microsoft SQL Server database (on-premises, in a container, or Azure SQL).
- A login with permission to `SELECT` and `UPDATE` the target tables and to read `INFORMATION_SCHEMA`.
- Internet access from wherever the app runs, so it can call `https://randomuser.me/api/`.

---

## Using the application

The screen has four panels from left to right: **Tables**, **Columns**, **Replace settings** and **Selected** (the replace list). The buttons at the top are **Connect**, **Execute**, **Save config** and **Load config**. Status and error messages appear under the top row and in the footer.

### 1. Connect to the database

Paste a SQL Server connection string into the **Connection string** field. The field is masked like a password. For example:

```
Data Source=localhost;Initial Catalog=MyDatabase;User ID=sa;Password=YourPassword;TrustServerCertificate=True;
```

Then click **Connect** or press **Enter**. The status line shows `Connecting...` and then `Connected to <database>`, and every base table appears in the **Tables** panel as `schema.table` (for example `dbo.Customers`).

> Tip: Recent versions of `Microsoft.Data.SqlClient` encrypt connections by default. If you connect to a local server with a self-signed certificate, add `TrustServerCertificate=True;` to your connection string.

### 2. Pick a table and a column

- Click a table in the **Tables** panel. It is highlighted and its columns are listed in the **Columns** panel.
- Click the column you want to anonymize. It is highlighted and shown under **Selected column** in the Replace settings panel.

Each panel has a filter box for large databases:

- Type part of a name and press **Enter** to filter the list. The filter ignores case.
- To see the full list again, clear the filter box and press **Enter**.
- The column filter stays active when you pick another table, so it is easy to find, say, every `Email` column.

### 3. Choose a replace type

In **Replace settings**, open the **Select replace type** dropdown and pick the kind of data to generate. The choice is shown under **Selected replace type**. See [Replace types](#replace-types) for what each option produces.

### 4. Preview the result (optional)

Click the blue **shuffle** button (*Show example for column*) to compare data before and after. This works with any column type:

- **Before** shows the first non-empty value currently in the selected column.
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
2. Click the red **ban** button (*Add values to keep*).
3. In the dialog, click the **+** icon to add a row, then type the exact value to keep, for example `admin@mycompany.com`.
4. Add as many values as you need. Use the trash icon to remove one.
5. Click **Save**.

Rows where the column **exactly** matches one of these values are skipped when you execute. Empty rows are ignored. **Cancel** closes the dialog and throws away your changes.

### 7. Execute

When the replace list is complete:

1. Consider clicking **Save config** first (see below), so you can run the same setup again later.
2. Click the red **Execute** button.
3. Confirm the browser prompt *"Execute replacements in database?"*.

A loading animation is shown while the application works. Progress messages such as `Starting replacements for <column>` appear in the status line. When it is done, you will see `Finished database replacements.` and the replace list is cleared.

- If you cancel the confirmation, nothing happens and your replace list is kept.
- If an error occurs, all changes are rolled back, you will see `An error occurred, all changes were rolled back.` plus the error, and your replace list is kept so you can fix the problem and try again.
- Columns in tables without a primary key, or with a composite primary key, are skipped with a message. The other columns are still processed.

Large tables can take a while. The application fetches random data in batches and sends the `UPDATE` statements in batches of 500.

If you see `COULD NOT CONTACT API, PLEASE TRY AGAIN!`, randomuser.me could not be reached or returned errors. The app retries several times before giving up, so try again later.

---

## Replace types

| Replace type | Badge in list | Example output | Notes |
|---|---|---|---|
| **Email** | ✉ envelope icon | `emma.johnson@nomail.com` | Always uses the `@nomail.com` domain |
| **First and last name** | `F&L` | `Emma Johnson` | Separated by a space |
| **First name** | `F` | `Emma` | |
| **Last name** | `L` | `Johnson` | |
| **Personal number (yyyymmdd-xxxx)** | 💳 card icon | `19840312-0718` | Swedish-style format. The date is a random birth date, the last four digits are random (`0000`–`9999`). It is **not** a valid checksum number. |
| **Phonenumber** | ☎ phone icon | `(272) 790-0888` | Format depends on the random person's nationality |
| **Username** | 👤 person icon | `bluefrog482` | From randomuser.me |
| **Firstname.Lastname** | `F.L` | `Emma.Johnson` | Handy for login names or display names |

Names may include accented or non-Latin characters, because randomuser.me returns people of many nationalities. Make sure your columns can store Unicode (`nvarchar`) if that matters.

---

## Saving and loading configurations

Setting up the replace list for a large database takes time, so you can save it and reuse it.

**Save config**

1. Build your replace list (including any values to keep).
2. Click **Save config**.
3. Enter a **Config name**. The dialog shows the JSON that will be stored.
4. Click **Save**.

**Load config**

- Click **Load config** and choose a saved configuration from the dropdown. It **replaces** the current replace list. Changes you make afterwards, or running Execute, do not change the saved config.
- Saved configs appear in the dropdown as soon as you save them. You don't need to reload the page.
- Connect to the database first, so the application can run the replacements.

**Where configs are stored**

- Configurations are stored in your **browser's local storage** under the key `DBAnonymizerConfigs`. They are tied to that browser and that site. They are not stored on the server and are not shared between machines.
- The **connection string is never saved**, only the table/column/replace-type list and values to keep.
- There is no delete button in the UI. To remove saved configs, delete the `DBAnonymizerConfigs` key from local storage in your browser's developer tools (Application → Local Storage).

A saved config looks like this:

```json
{
  "Name": "Test environment",
  "ReplaceObjects": [
    {
      "TableName": "dbo.Customers",
      "ColumnName": "Email",
      "ReplaceType": "Email",
      "ValuesToKeep": [ { "Value": "admin@mycompany.com" } ]
    },
    {
      "TableName": "dbo.Customers",
      "ColumnName": "FullName",
      "ReplaceType": "First and last name",
      "ValuesToKeep": []
    }
  ]
}
```

---

## Requirements and limitations

Check these before running against your database:

- **SQL Server only.** The app uses `Microsoft.Data.SqlClient`. Other database engines are not supported.
- **Each table needs a single-column primary key.** Rows are updated by primary key. Integer (`tinyint`, `smallint`, `int`, `bigint`, `decimal`), text (`char`, `varchar`, `nchar`, `nvarchar`) and `uniqueidentifier` keys are supported. Tables without a primary key, or with a composite primary key, are skipped.
- **Target columns should be text columns** (`varchar`, `nvarchar`, `char`, ...). The generated values are strings, so numeric or date columns will cause an error, and the whole run is rolled back.
- **Column length:** the generated value must fit in the column. For example, a personal number needs 13 characters. Values that are too long cause a SQL truncation error, and the whole run is rolled back.
- **NULL values are also replaced.** Every row that is not in *values to keep* gets a new value.
- **Values to keep** must match exactly. The comparison follows the column's collation, which is usually case-insensitive.
- **Triggers and constraints** on the target tables run as usual for every `UPDATE`. Unique constraints may, in rare cases, conflict with generated values.
- **One big transaction.** On very large tables the transaction can grow the transaction log and hold locks on the tables until it finishes. Run it when nobody else is using the database.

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

## Project structure

```
src/
├── Pages/
│   ├── Index.razor              # The main (and only) page: UI and interaction logic
│   └── _Host.cshtml             # Host page, JS helpers (confirm dialog, JSON viewer)
├── Components/
│   ├── SaveModal.razor          # "Save config" dialog
│   └── ItemsToKeepModal.razor   # "Values to keep" dialog
├── Data/
│   ├── AnonymizerService.cs     # DB access, randomuser.me calls, UPDATE generation
│   ├── ReplaceObject.cs         # Replace list entry + values to keep
│   ├── SaveConfig.cs            # Saved configuration models
│   ├── RandomUserClasses.cs     # JSON models for randomuser.me
│   └── MessageService.cs        # Status messages to the UI
├── Utilities/
│   └── AutoNumberToStringConverter.cs
├── Shared/MainLayout.razor      # Layout and footer status line
├── Startup.cs / Program.cs      # ASP.NET Core / Blazor Server setup
└── wwwroot/                     # Bootstrap, icons, CSS, JS
```

**Tech stack:** .NET 10 / ASP.NET Core 10, Blazor Server, Bootstrap 4, Open Iconic, [Blazored.Modal](https://github.com/Blazored/Modal), [Blazored.LocalStorage](https://github.com/Blazored/LocalStorage), [BlazorSize](https://github.com/EdCharbeneau/BlazorSize), Microsoft.Data.SqlClient.

---

## Deployment

Every push to `main` runs the GitHub Actions workflow [`.github/workflows/main_anonymizer.yml`](.github/workflows/main_anonymizer.yml). It builds and publishes the app with .NET 10 and deploys it to the Azure Web App `anonymizer`, using the publish profile stored in the `AZUREAPPSERVICE_PUBLISHPROFILE` repository secret. You can also start it manually with *workflow_dispatch*.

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
