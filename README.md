# Re Tally

A desktop double-entry accounting application for Windows, built with C#, .NET 10, WPF,
SQLite and EF Core in an MVVM layout. It is inspired by the way TallyPrime lays out
masters, vouchers and reports, with a Word/Excel-style ribbon and a keyboard-friendly
workspace.

> **Status: 0.1.0-alpha.** The core ledger is functional and every posting is checked, but
> this is pre-release software. Do not use it as the only copy of real books. Back up
> regularly, and expect breaking changes between alpha releases.

## What works

- **Companies** — create, switch, unique names (case-insensitive), mailing/GST/PAN details,
  books-begin date and base currency.
- **Financial years** — open the next year, switch the active year, close a year
  permanently; overlapping years and postings into closed years are rejected.
- **Chart of accounts** — multi-level account groups (asset, liability, equity, income,
  expense) and ledgers with per-year opening balances, bill-wise flags and cost-centre
  settings.
- **Vouchers** — payment, receipt, journal and contra, with separate number series
  (`PMT-0001`, `RCT-0001`, …). A voucher must have at least two lines and debit must equal
  credit; lines cannot carry both sides; amounts are `decimal` with two decimal places.
- **Trial balance** — opening balances plus every posted voucher, totalled by ledger with
  debit/credit columns and a balance check.
- **Audit trail** — append-only, enforced by the EF change tracker *and* SQLite triggers.
- **Backup** — a safe online copy of the live database from the ribbon's Backup button.
- **Data safety** — SQLite in WAL mode, one transaction per posting, no edit or delete path
  for posted vouchers.

## Requirements

- Windows 10 or 11 (x64).
- No .NET installation needed for release builds: they are published self-contained.
- Building from source needs the .NET 10 SDK.

## Install a release

Two options:

**Installer (recommended):** download `ReTally-<version>-win-x64-setup.exe` from the Releases page
and run it. It installs per-user (no administrator rights needed), creates Start Menu and
(optionally) desktop shortcuts, and adds an entry to "Apps & features" so you can uninstall
it cleanly. Your books live in `%LOCALAPPDATA%\ReTally\retally.db` and survive an uninstall.

**Portable:** download `ReTally-<version>-win-x64.zip`, extract it anywhere, and run
`ReTally.exe`.

The application stores its data in `%LOCALAPPDATA%\ReTally\retally.db`. Delete that file to
start with empty books (a new, migrated database is created on the next launch).

## Build from source

```powershell
dotnet build ReTally.slnx
dotnet test ReTally.slnx
dotnet run --project src/ReTally.Desktop
```

If the machine has no system-wide .NET 10 runtime, the workspace can use the local SDK in
`.dotnet`:

```powershell
$env:DOTNET_ROOT = "E:\ReTally\.dotnet"
.\run.cmd
```

To produce a release zip yourself:

```powershell
.\publish.ps1 -Version 0.1.0-alpha
```

The zip, its SHA-256 checksum and the publish folder appear under `dist/`.

## Demo data

The repository includes a seeding tool used during development:

```powershell
.\seed-sample.ps1    # rebuild testdata\retally-sample.db
.\run-sample.ps1     # open the app against that database
.\seed-software.ps1  # add the demo companies to the normal database, keeping existing data
```

## Project layout

| Project | Responsibility |
| --- | --- |
| `src/ReTally.Domain` | Entities and invariants: companies, years, groups, ledgers, vouchers, audit rules. |
| `src/ReTally.Application` | Use cases, validation, read models, repository/unit-of-work abstractions. |
| `src/ReTally.Infrastructure` | EF Core mappings, migrations, repositories, SQLite backup and audit writing. |
| `src/ReTally.Desktop` | WPF shell, views and view models. |
| `tools/ReTally.Seed` | Development and demo data seeder. |
| `tests/*` | xUnit suites for domain rules, SQLite integration and dialog view models. |

## Known limitations

- Vouchers cannot be edited, cancelled or reversed yet; the register is append-only.
- No bill-wise allocation, cost-centre entry or GST computation on voucher lines yet.
- No printing, PDF or Excel export.
- Masters are create-only (no rename or delete).
- Single user, single database file; no network or multi-company sync.
- Reports beyond the trial balance (P&L, balance sheet, day book, ledger accounts) are not
  implemented.

## Licence

MIT — see [LICENSE](LICENSE).
