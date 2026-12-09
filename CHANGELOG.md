# Changelog

All notable changes to NestSlate are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Solution structure: Domain, Application (CQRS with an in-house dispatcher), Infrastructure, Sources, Api and Workers,
  with an Angular workspace for the portal, the display and shared widgets.
- MySQL 8.4 with EF Core 10 (`MySql.EntityFrameworkCore`): UUIDv7 keys as `BINARY(16)`, UTC `DATETIME(6)`, a start-up
  guard that refuses other server versions, and local Docker with Mailpit.
- First-run setup in the browser: the first person creates the site administrator with a passkey. From the server's
  machine or local network no code is needed during the first hour; otherwise a one-time setup code is required, written
  to `App_Data/setup-code.txt` and the log. Untrusted proxies always require the code; `Setup:RequireCode` forces it.
  Setup closes once the site administrator exists; `scripts/reset.ps1` reopens it.
- Forwarded headers are trusted only from proxies listed in `ReverseProxy:KnownProxies`.
- Passwordless sign-in with ASP.NET Core Identity passkeys; one-time e-mail codes (six digits, ten minutes, five
  attempts) when an e-mail server is configured.
- The site administrator signs in with a passkey only, in a session of at most eight hours.
- Passkey management: list, add and remove; the last passkey cannot be removed while it is the only way in.
- NestSlate Admin: optional e-mail server settings with the password encrypted (ASP.NET Core Data Protection) and a
  test message. Without e-mail, notifications are in-app only.
- Portal pages for setup, sign-in, home and e-mail settings in the brand's colours and logos, in Norwegian and English.
- Rate limiting on authentication endpoints.
- Architecture tests: 300-line limit for every source file, JSDoc on TypeScript exports, CQRS conventions, brand
  palette and asset copies, and nb/en translation parity.
- `build/check.ps1` runs every check locally.
