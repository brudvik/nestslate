# Beslutninger

Nyeste først. Hver beslutning har dato, hva som ble bestemt og hvorfor.

## 2026-12-09 – EF Core 10 med Oracles MySQL-provider, som Mimir

**Bestemt:** `MySql.EntityFrameworkCore` 10.0.x (Oracle) med EF Core 10 og ASP.NET Core Identity 10, samme oppsett som MimirLineage.

**Hvorfor:** Pomelo har ingen versjon for EF Core 10, og EF Core 9 er ute av support fra november 2026. Identity 10 gir innebygde passnøkler (WebAuthn, `IdentitySchemaVersions.Version3`), slik Mimir bruker dem.

**Konvensjoner (fra Mimir):**
- Alle `Guid` er UUIDv7 (`Guid.CreateVersion7()`) lagret som `BINARY(16)` i big-endian (`GuidBinary`), så nye rader havner sist i indeksen.
- `DateTime` lagres som `DATETIME(6)` i UTC.
- Tilkoblingen ber alltid eksplisitt om `utf8mb4` (`WithCharset`), ellers kan MySql.Data velge feil tegnsett.

**Kjente begrensninger i Oracle-provideren (fra Mimir B63):**
- Ingen eide JSON-typer eller primitive samlinger; JSON lagres som tekst med egen konvertering.
- `Contains` over en liste med Guid feiler; bruk join eller enkeltoppslag.
- `DateOnly` kan skrives, men ikke leses tilbake; lagres via `DateTime`-konvertering.
- Lisens: GPLv2 med Universal FOSS Exception. Vi drifter tjenesten selv og distribuerer ikke programvaren.

Vurderes på nytt hvis Pomelo slipper en EF Core 10-versjon. Bare `NestSlate.Infrastructure` refererer provideren.

## 2026-12-09 – MySQL 8.4 LTS, ikke 5.7

**Bestemt:** NestSlate støtter bare MySQL 8.4 LTS.

- **Server:** 5.7 og 8.4 kjører side om side; 8.4 lytter på port **3308**. Tilkoblingsstrengen i produksjon har alltid `Port=3308`.
- **Vern:** API og workers kjører `SELECT VERSION()` ved oppstart og nekter å starte hvis svaret ikke begynner med `8.4.` (`MySqlVersionGuard`). En glemt port kan da aldri sende migreringer til 5.7 på 3306.
- **Lokalt:** 8.4 kjører i Docker (`docker-compose.yml`) på port 3311, sammen med Mailpit (SMTP 1026, UI 8026). Portene kolliderer ikke med lokal 5.7 (3306/3307) eller Mimir (3310, 1025/8025).
- **Tegnsett:** `utf8mb4` / `utf8mb4_0900_ai_ci`. Den skiller ikke aksenter, så søk etter «Hakon» finner «Håkon». Sortering i språkets rekkefølge gjøres i klienten med `Intl.Collator`.
- **Typer:** `DATETIME(6)` i UTC, UUIDv7 som `BINARY(16)`, JSON som tekst for widget-innstillinger.
- **Brukere på serveren:** migreringer kjøres med en egen DDL-bruker; appbrukeren får bare DML. Appbrukeren bruker `caching_sha2_password`.

**Hvorfor:** 5.7 har ikke fått sikkerhetsoppdateringer siden oktober 2023, og 8.4 gir CTE-er, vindusfunksjoner og `CHECK`-regler.

## 2026-12-09 – Innlogging: egen ASP.NET Core Identity uten passord

**Bestemt:** egen Identity 10 med e-postkode (6 siffer), Google, Apple, Microsoft og passnøkler. Passord er valgfritt og tilbys ikke først. Invitasjonen bekrefter e-posten.

**Hvorfor:** minst friksjon for familier, ingen kostnad per aktiv bruker, innloggingsside under eget merke og full kontroll over invitasjonsflyten. Entra External ID eller Auth0 kan kobles på senere som ekstern innlogging for bedriftskunder.

## 2026-12-09 – Søppeltømming starter med ICS

**Bestemt:** start med ICS og to–tre kommunale kilder. Flere kommuner legges til som egne `ISourceProvider`.

**Hvorfor:** det finnes ingen felles nasjonal API for tømmekalendere.

## 2026-12-09 – Egen dispatcher i stedet for MediatR

**Bestemt:** tynn egen dispatcher (`ICommand`, `IQuery<T>`, handlere registrert ved assembly-skanning).

**Hvorfor:** MediatR har kommersiell lisens fra versjon 13, og behovet er lite.
