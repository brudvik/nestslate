<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/svg/nestslate-logo-stacked-dark.svg">
    <img src="assets/svg/nestslate-logo-stacked-light.svg" alt="NestSlate" width="220">
  </picture>
</p>

<p align="center"><strong>One family board, built online, shown on every screen in the house.</strong></p>

<p align="center">
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-15977F"></a>
  <img alt="Status: early development" src="https://img.shields.io/badge/status-early%20development-FB7657">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="Angular 21" src="https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white">
  <img alt="MySQL 8.4" src="https://img.shields.io/badge/MySQL-8.4-4479A1?logo=mysql&logoColor=white">
  <img alt="Passkeys" src="https://img.shields.io/badge/auth-passkeys-5041D7">
  <img alt="Languages: nb, en" src="https://img.shields.io/badge/i18n-nb%20%7C%20en-202D45">
  <img alt="Self-hosted" src="https://img.shields.io/badge/self--hosted-yes-15977F">
</p>

<p align="center">
  <img src="docs/screenshots/en/display-kitchen.png" alt="A NestSlate board on a kitchen screen: clock, weather, power price, calendar, departures, weekly menu, tasks with stars, shopping list and occasions" width="900">
</p>

---

NestSlate is a self-hosted **family dashboard on the web**. The family builds its board in **NestSlate Studio** –
weather, calendars, power prices, departures, the weekly menu, shopping lists, tasks, birthdays, news, photos and
smart-home status – and any tablet or TV becomes a wall display by scanning a QR code (**NestSlate Connect**). A
display can be revoked instantly and falls back to its locked screen.

- **Simple to start.** The first person to open a new installation creates the site administrator with a passkey.
- **Passwordless.** Passkeys everywhere; one-time e-mail codes only when an e-mail server is configured.
- **Runs without e-mail.** E-mail is optional; without it every notification is in-app.
- **Norwegian and English** from the first line, switchable at runtime – per person and per screen.
- **Private by design.** Your family's data stays on your own server; screens in shared rooms can hide private widgets.

## The apps

NestSlate has three faces: **Studio** where the family plans, **Display** on the wall, and **Admin** for whoever runs
the server. The screenshots show a demo family, *Familien Nordli* in Oslo, with live data from MET, Entur and
hvakosterstrommen.no.

### NestSlate Studio – build the board

<a href="docs/screenshots/en/studio-editor.png"><img src="docs/screenshots/en/studio-editor.png" alt="NestSlate Studio editing the kitchen board with the weather widget selected" width="720"></a>

Drag widgets onto a 12-column grid and see them with real data while you build. Each board can have extra layouts for
parts of the day, widgets can be stacked by priority, and the same place shows lists, the dinner plan, birthdays,
messages, photos, sources and members. **[Read more about Studio →](docs/studio.md)**

### NestSlate Display – on the wall

<a href="docs/screenshots/en/display-hall.png"><img src="docs/screenshots/en/display-hall.png" alt="NestSlate Display in the hall: clock, messages, weather, departures, news, kitchen timer and power price" width="720"></a>

A light PWA for tablets and TVs. It pairs by QR code with **NestSlate Connect**, updates live over SignalR, has its own
name, language and time zone, can rotate between boards and dim at night. Revoke it and it locks at once.
**[Read more about Display →](docs/display.md)**

### NestSlate Admin – run the installation

<a href="docs/screenshots/en/admin-overview.png"><img src="docs/screenshots/en/admin-overview.png" alt="NestSlate Admin overview: accounts, families, screens online, version, database and services" width="720"></a>

The site administrator sees numbers, never family content: version and updates, database health and migrations,
family administrators, optional e-mail and the shared data sources (MET, Entur, Min Renovasjon, power support).
**[Read more about Admin →](docs/admin.md)**

## Architecture

| Layer | What it holds |
|---|---|
| `NestSlate.Domain` | Entities, rules and domain events; no dependencies |
| `NestSlate.Application` | Commands and queries (CQRS) with one handler each, through a small in-house dispatcher |
| `NestSlate.Infrastructure` | EF Core 10 on MySQL 8.4, ASP.NET Core Identity (passkeys), e-mail, encryption of secrets |
| `NestSlate.Sources` | One provider per data source (Yr, ICS calendars, waste collection, …) |
| `NestSlate.Api` | Minimal APIs, authentication ceremonies, SignalR hub for displays |
| `NestSlate.Workers` | Background refresh of data sources |
| `web/projects/portal` | NestSlate Studio and Admin (Angular) |
| `web/projects/display` | NestSlate Display, a light PWA for wall screens |
| `web/projects/widgets` | NestSlate Widgets, shared by Studio and Display |

Design decisions are recorded in [docs/beslutninger.md](docs/beslutninger.md) and the plan in
[docs/NestSlate-plan.md](docs/NestSlate-plan.md). Brand assets live in [assets/](assets/README.md) and are the only
source of logos, icons and colours.

## Getting started

Requirements: .NET SDK 10, Node 22+, Docker.

```sh
# 1. MySQL 8.4 on 127.0.0.1:3311 and Mailpit on 1026 (UI http://localhost:8026)
cp .env.example .env
docker compose up -d --wait

# 2. API on http://localhost:5180 – migrates the database in Development
dotnet tool restore
dotnet run --project src/NestSlate.Api

# 3. Portal on http://localhost:4200 (proxies /api to 5180)
cd web
npm ci
npx ng serve portal
npx ng serve display     # http://localhost:4300
```

Open <http://localhost:4200>. Without a configured database, setup first asks for the MySQL 8.4 server, database and
account (in Development the Docker database is already configured). Then create the site administrator with a passkey. From the server itself or your home
network that is all, during the first hour after start-up. From anywhere else NestSlate asks for the **setup code**,
which is in `App_Data/setup-code.txt` in the NestSlate folder on the server (and in the log). Setup closes as soon as
the site administrator exists. Behind a reverse proxy, list it in `ReverseProxy:KnownProxies` or set
`Setup:RequireCode` to `true`.

After updating NestSlate outside Development, open **Admin › Overview**. If the new version needs new tables, it lists
them and applies them, with a MySQL account that may change tables when the app account may not. That account is used
once and never stored.

Lost access to the site administrator? `./scripts/reset.ps1` deletes the site administrator account(s) and reopens
setup; families and displays are kept.

## Checks

```powershell
./build/check.ps1        # .NET build + tests (integration tests need Docker), Angular builds + tests
```

The architecture tests enforce the house rules: no source file over 300 lines, documented code, CQRS conventions,
colours only from the brand palette, `web/brand` identical to `assets/`, and the same translation keys in nb and en.

## Server

MySQL 8.4 runs on port **3308** beside 5.7; NestSlate accepts nothing but MySQL 8.4. Point the API and the workers at
the same data folder (`NestSlate:DataPath`, for example `D:\NestSlateData`): it holds the database settings saved by
setup and the Data Protection keys. Back it up with the database.

See [CHANGELOG.md](CHANGELOG.md) for what has changed.

## Releases

A release is a GitHub release `v{version}` with three files: `NestSlate.{version}.{date}.zip` (the API with the portal
and Display, and the workers), its signature `.zip.sig`, and `NestSlate.Updater.{version}.{date}.zip`. Servers install
it from Admin › Updates; [deploy/](deploy) has the first install for Windows and Linux.

```powershell
./build/new-release-key.ps1             # once: the signing key, private half outside the repository
./build/release.ps1 -Version 1.0.0      # on main, after a PR moved [Unreleased] to "## [1.0.0] - yyyy-MM-dd"
```

`release.ps1` checks that main is clean and pushed, takes the release notes from CHANGELOG.md, runs `check.ps1`,
builds and signs the package (`package.ps1`), verifies the signature with the updater's public key and publishes the
release with `gh`. `-Draft` makes a draft to look at on GitHub first.

## License

NestSlate is released under the [MIT License](LICENSE).
