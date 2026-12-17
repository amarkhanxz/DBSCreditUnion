# DBS Credit Union – Staff Banking System

**B7IS111 Object Oriented Programming – CA 2 (Repeat)**
C# WPF (.NET Framework 4.8), three-tier architecture, MS SQL Server back end.

**▶ Live demo page (video + screenshots): https://amarkhanxz.github.io/DBSCreditUnion/**

![Accounts screen](Docs/screenshots/3_accounts.png)


Full technical documentation (architecture, database design, requirement traceability, screenshots, testing) is in [Docs/Technical_Documentation.pdf](Docs/Technical_Documentation.pdf).

---

## 1. Folder contents

| Path | Contents |
|------|----------|
| `DBSCreditUnion.sln` | Visual Studio 2022 solution |
| `DBSCU.UI/` | **Presentation tier** – WPF application (`DBSCreditUnion.exe`), `App.config` |
| `DBSCU.Business/` | **Business tier** – services, validation, authentication, XML serialisation |
| `DBSCU.DataAccess/` | **Data tier** – ADO.NET repositories calling stored procedures |
| `DBSCU.Models/` | Shared entity classes (`Account`, `CurrentAccount`, `SavingsAccount`, `Transaction`, …) |
| `DBSCU.Tests/` | MSTest suite: 97 tests across all tiers (REQ 12) |
| `Database/` | All SQL: create database, tables, stored procedures, seed users, sample data, `SetupDatabase.bat` |
| `Docs/` | Technical documentation (PDF + HTML) and screenshots |

## 2. Requirements

* Windows with **Visual Studio 2022** (".NET desktop development" workload) or the .NET SDK
* **.NET Framework 4.8** (included with Windows 10/11)
* **SQL Server** (Express, Developer or LocalDB) and SSMS or `sqlcmd`

## 3. Setting up the database

**Option A – batch file (uses `sqlcmd`):**

```bat
cd Database
SetupDatabase.bat .\SQLEXPRESS sample
```

The first argument is the SQL Server instance (default `.\SQLEXPRESS`). The word `sample` also loads three demo accounts. Leave it out to start with an empty grid.

**Option B – SSMS:** open and execute the scripts in order:

1. `01_CreateDatabase.sql`
2. `02_CreateTables.sql`
3. `03_StoredProcedures.sql`
4. `04_SeedUsers.sql`
5. `05_SampleAccounts.sql` *(optional)*

If your SQL Server instance is not `.\SQLEXPRESS`, change `Data Source` in **both** `DBSCU.UI/App.config` and `DBSCU.Tests/App.config` (for example `localhost` or `(localdb)\MSSQLLocalDB`).

## 4. Running the application

Open `DBSCreditUnion.sln` in Visual Studio, set **DBSCU.UI** as the start-up project and press **F5**.
Or from a terminal:

```bat
dotnet build DBSCreditUnion.sln
DBSCU.UI\bin\Debug\net48\DBSCreditUnion.exe
```

### Staff logins

| Username | Password |
|----------|----------|
| `admin`  | `Admin@123` |
| `staff`  | `Staff@123` |

## 5. Running the tests

In Visual Studio use **Test ▸ Run All Tests**, or:

```bat
dotnet test DBSCreditUnion.sln
```

The Data tier integration tests need the database from step 3. They create their own accounts and delete them afterwards. If SQL Server is not reachable they are reported as *Inconclusive*; the other tests still run.

## 6. Configuration

`DBSCU.UI/App.config`

```xml
<appSettings>
  <add key="DefaultSortCode" value="101010" />   <!-- REQ 6: read-only default sort code -->
</appSettings>
```
