# NestSlate

Familietavle på nett: familien bygger tavla i NestSlate Studio, og nettbrett og TV-skjermer kobles til med QR-kode (NestSlate Connect).

- Plan: [docs/NestSlate-plan.md](docs/NestSlate-plan.md)
- Beslutninger: [docs/beslutninger.md](docs/beslutninger.md)
- Interaktivt konsept: [docs/konsept/index.html](docs/konsept/index.html)
- Merkevare: [assets/](assets/README.md)

## Teknologi

.NET 10 · ASP.NET Core · EF Core 10 (MySql.EntityFrameworkCore) · MySQL 8.4 · SignalR · CQRS (egen dispatcher) · Angular 21 · Transloco (nb/en)

## Kom i gang

Krav: .NET SDK 10.0.4xx, Node 22+, Docker.

```sh
# 1. Database og e-postfanger (MySQL 8.4 på 3311, Mailpit på 1026/8026)
cp .env.example .env
docker compose up -d --wait

# 2. API (migrerer databasen automatisk i Development)
dotnet tool restore
dotnet run --project src/NestSlate.Api
#   http://localhost:5xxx/health  →  {"status":"ok","mysql":"8.4.x"}

# 3. Workers (henting av datakilder)
dotnet run --project src/NestSlate.Workers

# 4. Web
cd web
npm install
npx ng serve portal     # Studio + Admin
npx ng serve display    # NestSlate Display
```

E-post som sendes lokalt havner i Mailpit: <http://localhost:8026>.

## Tester

```sh
dotnet test NestSlate.slnx      # integrasjonstestene starter en egen mysql:8.4-container (krever Docker)
```

## Migreringer

```sh
dotnet tool run dotnet-ef migrations add <Navn> -p src/NestSlate.Infrastructure -s src/NestSlate.Api -o Persistence/Migrations
```

## Struktur

```
src/
  NestSlate.Domain          entiteter, regler, domenehendelser
  NestSlate.Application     kommandoer, spørringer, dispatcher
  NestSlate.Infrastructure  EF Core, MySQL, versjonsvern
  NestSlate.Sources         ISourceProvider per datakilde
  NestSlate.Api             ASP.NET Core, SignalR DisplayHub
  NestSlate.Workers         henting av kilder, outbox
tests/
  NestSlate.Domain.Tests, NestSlate.Application.Tests, NestSlate.IntegrationTests
web/                        Angular-arbeidsområde
  projects/portal           Studio + Admin
  projects/display          lett PWA for skjermer
  projects/widgets          NestSlate Widgets
deploy/mysql/init           lokal databaseinit for Docker
docs/                       plan, beslutninger, konsept
```

## Servermiljø

MySQL 8.4 kjører på port **3308** (5.7 på samme server bruker 3306). API og workers nekter å starte mot noe annet enn MySQL 8.4.
