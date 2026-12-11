# CLAUDE.md – NestSlate

Self-hosted family dashboard: .NET 10 API + Angular 21, MySQL 8.4. Families build a board in NestSlate Studio;
tablets and TVs pair by QR code (NestSlate Connect) and can be revoked instantly.

## Read first, every session
1. `docs/beslutninger.md` – **what is decided**. Not written there = not decided.
2. `docs/NestSlate-plan.md` – the plan and roadmap.
3. Reference implementation for patterns (Identity passkeys, EF on MySQL 8.4, check script): `../MimirLineageRelease`.

## Working agreement
- **Everything in English: code, identifiers, comments, README, CHANGELOG.** Chat with the owner is in Norwegian.
  `docs/` may stay Norwegian.
- **Everything user-facing is translatable (nb + en).** API errors return keys (`{ "code": "auth.invalid_code" }`),
  never display text. Angular: no literal user-facing strings in templates; keys in `public/i18n/{nb,en}.json`.
  Server-generated text (e-mail) from `Resources/*.{nb,en}.json`. A test fails if a key exists in only one language.
- **Thorough documentation in the source.** .NET: XML docs on every public member (CS1591 is an error in `src/`).
  Angular: a JSDoc comment on every export (tested). Explain *why*, not only *what*.
- **Small files, one responsibility each:** no source file (.cs, .ts, .html, .scss, .mjs, .ps1 – tests too) over
  **300 lines**. Split by responsibility *before* a file reaches the limit. EF migrations are exempt. Tested by
  `NestSlate.ArchitectureTests.FileSizeTests`.
- **CQRS:** every use case is a command (`ICommand`) or query (`IQuery<T>`) as a public `sealed record`, with exactly
  one `internal sealed` handler in the same file, found by assembly scanning and called through `IDispatcher`. No
  MediatR. Domain depends on nothing; Application does not reference Infrastructure, the database provider or
  ASP.NET Core. Tested by `CqrsTests`.
- **Authentication ceremonies are protocol code** in `src/NestSlate.Api/Auth` and use Identity's `UserManager`/
  `SignInManager` directly; they are not wrapped in commands.
- **Brand:** logos, icons and colours come only from `assets/`. `web/brand` is a copy made by
  `node web/scripts/sync-brand.mjs`; colours are declared once in `web/styles/_palette.scss` (matching
  `assets/colors/palette.json`) and used as `var(--ns-…)` everywhere else. Tested by `BrandTests`.
- **Database from setup:** the API starts without a database; setup's database step saves it encrypted in
  `{NestSlate:DataPath}/database.json` (configuration wins). The step is offered only while no settings exist at all;
  an unreachable database answers `503 database.unavailable` and never reopens it.
- **E-mail is optional.** Only through `IEmailSender`; the site administrator configures it in Admin and its password
  is encrypted with `ISecretProtector`. Without e-mail, notifications are in-app. Never log recipients or bodies.
- **Site administrator:** created through first-run setup, passkey only, never e-mail codes. No setup code from the
  local network in the first hour; otherwise the code from `App_Data/setup-code.txt` (`SetupAccess`). Forwarded
  headers are trusted only from `ReverseProxy:KnownProxies`. `scripts/reset.ps1` reopens setup.
- **CHANGELOG.md** (Keep a Changelog): every user-visible change gets a line under `[Unreleased]` in the same PR.
- **Git:** feature branch, commit after each finished and tested piece, run `.\build\check.ps1`, open a PR with `gh`.
  No GitHub Actions: the PR says what was run locally. The owner merges. Never push directly to `main`.
- **Flag security-critical changes explicitly** for owner review: authentication, authorization, display pairing and
  revocation, admin, secrets, anything touching personal data in logs.

## Ports (local)
API 5180 · portal 4200 · display 4300 · MySQL 3311 · Mailpit 1026 (UI 8026) · Redis 6380 (profile `scale`).
Server: MySQL 8.4 on 3308.

## Commands
```
docker compose up -d --wait                          # copy .env.example → .env first
dotnet run --project src/NestSlate.Api               # http://localhost:5180, logs the setup code on first run
dotnet test NestSlate.slnx                           # integration tests need Docker
dotnet tool run dotnet-ef migrations add <Name> -p src/NestSlate.Infrastructure -s src/NestSlate.Api -o Persistence/Migrations
cd web && npx ng serve portal                        # http://localhost:4200
cd web && npx ng test portal --watch=false
.\build\check.ps1                                    # before every PR
.\build\release.ps1 -Version x.y.z                    # owner, on main: package, sign, GitHub release
.\scripts\reset.ps1                                  # reopen first-run setup
```
