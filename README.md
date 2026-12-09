<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/svg/nestslate-logo-stacked-dark.svg">
    <img src="assets/svg/nestslate-logo-stacked-light.svg" alt="NestSlate" width="220">
  </picture>
</p>

<p align="center"><strong>One family board, built online, shown on every screen in the house.</strong></p>

<p align="center">
  <img alt="Status: early development" src="https://img.shields.io/badge/status-early%20development-FB7657">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="Angular 21" src="https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white">
  <img alt="MySQL 8.4" src="https://img.shields.io/badge/MySQL-8.4-4479A1?logo=mysql&logoColor=white">
  <img alt="Passkeys" src="https://img.shields.io/badge/auth-passkeys-5041D7">
  <img alt="Languages: nb, en" src="https://img.shields.io/badge/i18n-nb%20%7C%20en-202D45">
  <img alt="Self-hosted" src="https://img.shields.io/badge/self--hosted-yes-15977F">
</p>

---

NestSlate is a self-hosted **family dashboard on the web**. The family builds its board in **NestSlate Studio** –
weather, calendars, waste collection, power prices, transit, shopping lists, tasks and smart-home status – and any
tablet or TV becomes a wall display by scanning a QR code (**NestSlate Connect**). A display can be revoked instantly
and falls back to its locked screen.

- **Simple to start.** The first person to open a new installation creates the site administrator with a passkey.
- **Passwordless.** Passkeys everywhere; one-time e-mail codes only when an e-mail server is configured.
- **Runs without e-mail.** E-mail is optional; without it every notification is in-app.
- **Norwegian and English** from the first line, switchable at runtime.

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
