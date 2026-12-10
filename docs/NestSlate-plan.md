# NestSlate – konsept og løsningsplan

Én familietavle, bygget på nett, vist på alle skjermer i huset. Familien setter sammen tavla i NestSlate Studio. En skjerm i gangen viser en QR-kode til et familiemedlem skanner den, og låser seg igjen i samme sekund tilgangen trekkes tilbake.

- Interaktivt konsept (med demo av QR-tilkobling): [konsept/index.html](konsept/index.html), publisert på <https://claude.ai/artifact/UdpnWxC3aLssGUiKmsCbDj>
- Beslutninger: [beslutninger.md](beslutninger.md)
- Merkevare, logoer og farger: [`../assets`](../assets/README.md)

## Moduler

| Modul | Rolle | I koden |
|---|---|---|
| NestSlate | Hovedplattformen: kontoer, familier, API, drift | `src/NestSlate.Api`, `Domain`, `Application`, `Infrastructure` |
| NestSlate Studio | Dashboardbygger med dra-og-slipp og oppsett per skjermtype | `web/projects/portal` |
| NestSlate Display | Visningsklient: lett PWA for nettbrett, TV og stående skjermer, frakoblet fra cache | `web/projects/display` |
| NestSlate Connect | QR-kobling, enhetstoken og tilbaketrekking i sanntid | `Device`, `DisplayHub` |
| NestSlate Sources | Integrasjoner som henter, normaliserer og cacher på serveren | `src/NestSlate.Sources`, `src/NestSlate.Workers` |
| NestSlate Admin | Administrasjon for SuperAdmin og familieadministratorer | `web/projects/portal` |
| NestSlate Widgets | Angular-komponentbibliotek med felles størrelser, farger og språk | `web/projects/widgets` |

## Roller og tilgang

Tilgang følger familien, ikke plattformen. SuperAdmin forvalter kontoer, men ser ikke innholdet i familiene. Supporttilgang gis tidsbegrenset av familieadministratoren og logges.

| Handling | SuperAdmin | Familieadmin | Medlem | Skjerm |
|---|---|---|---|---|
| Opprette familieadministratorer | Ja | Nei | Nei | Nei |
| Opprette og slette familier | Nei | Ja | Nei | Nei |
| Invitere og fjerne medlemmer | Nei | Ja | Nei | Nei |
| Legge til kilder med nøkler | Nei | Ja | Valgfritt | Nei |
| Bygge og redigere tavler | Nei | Ja | Valgfritt | Nei |
| Koble til skjerm (skanne QR) | Nei | Ja | Ja | Nei |
| Trekke tilbake skjerm | Nei | Ja | Egne | Nei |
| Se tavler | Nei | Ja | Ja | Én |
| Krysse av handleliste og gjøremål | Nei | Ja | Ja | Nei (bare i portalen) |
| Se familiens innhold | Med samtykke | Ja | Ja | Én tavle |

«Valgfritt» betyr at familieadministratoren gir rettigheten per medlem. En administrator kan ha flere familier, og en bruker kan være medlem i flere.

## Innlogging

Mål: fra invitasjon til familietavle på under ett minutt. Egen ASP.NET Core Identity, uten passord.

**Første oppstart:** første person åpner `/setup`, kobler til MySQL 8.4 (steg 1, bare når ingen database er satt opp) og oppretter SiteAdmin med passnøkkel (steg 2). Fra hjemmenettet trengs ingen kode den første timen; ellers står oppsettkoden i `App_Data/setup-code.txt` på serveren. Deretter er oppsettet stengt; `scripts/reset.ps1` åpner det igjen.

**E-post er valgfritt.** SiteAdmin setter opp SMTP i Admin (passordet krypteres). Uten e-post brukes bare passnøkler og varsler i appen.

1. **Inviter:** administratoren skriver inn navn og e-post, eller viser en invitasjons-QR.
2. **Åpne:** lenken bekrefter e-posten, så ingen egen verifisering trengs.
3. **Konto:** passnøkkel, eller 6-sifret e-postkode når e-post er satt opp. Navnet er fylt ut.
4. **Inne:** medlemmet ser tavla med en gang; administratoren får varsel.

- E-postkode i stedet for bare lenke, så det virker når e-posten leses på PC og innloggingen skjer på mobil.
- Passnøkler etter første innlogging, med den innebygde støtten i Identity 10 (som i Mimir).
- 90 dagers glidende økt på egen mobil; ny bekreftelse for å slette familie, legge inn API-nøkler eller trekke tilbake alle skjermer.
- SiteAdmin logger inn bare med passnøkkel (økt på maks 8 timer). Familieadministratorer må ha passnøkkel.
- Barneprofiler uten innlogging (navn, farge, avatar). Besteforeldre kan få begrenset tilgang til én tavle.
- Vipps Login vurderes i fase 2.

## NestSlate Connect

Koden alene gir ingen tilgang: QR-koden er en kortlivet invitasjon til å godkjenne, ikke en nøkkel.

| Steg | Display | API og SignalR | Mobil |
|---|---|---|---|
| Start | Åpner `/display`, har ikke token | Oppretter paringssesjon med kode og sesjonshemmelighet | |
| Vis | Viser QR til `/koble/{kode}` og koden i klartekst | Skjermen lytter i `pairing:{id}` | |
| Skann | | | Skanner, logger inn om nødvendig |
| Bekreft | | Viser kode, enhetsinfo og familiens tavler | Velger familie, tavle og navn, bekrefter at koden stemmer |
| Godkjenn | | `ApprovePairing`: oppretter `Device`, lagrer token-hash, logger | |
| Lever | Mottar token én gang, lagrer i IndexedDB, henter tavla | Sender token til pairing-gruppen, varsler familieadmin | |
| Vis tavle | Kobler til hub som `device:{id}` | Skyver nye data når kilder eller oppsett endres | |
| Trekk tilbake | Sletter token og cache, ny sesjon, ny QR | `RevokeDevice`: sender `revoked`, lukker forbindelsen | Trykker «Trekk tilbake» |

- **Paringskode:** 8 tegn base32 uten O/0/I/1, gyldig 5 min, fornyes automatisk, rate-limit per IP og kode, engangsbruk bundet til sesjonshemmeligheten.
- **Enhetstoken:** 256 bit tilfeldig, lagres som SHA-256-hash, bare lesetilgang til én tavle, roteres ved ny tilkobling og hver 30. dag.
- **Tilbaketrekking:** SignalR `revoked` + abort, mellomvare avviser tokenet på alle kall, frakoblet skjerm låses ved neste kontakt, valgfri lås etter 24 t uten kontakt.
- **QR-bytte** er hovedrisikoen (noen viser sin egen skjerms kode til et familiemedlem). Mottiltak: godkjenningen viser kode og enhetsinfo og krever bekreftelse, og familieadmin varsles om hver ny enhet.

## NestSlate Studio

Rutenett med 12 kolonner som skaleres til skjermen. Hver widget har minste og største størrelse og et JSON Schema som bygger innstillingsskjemaet. En tavle kan ha egne oppsett for liggende nettbrett, TV og stående skjerm. Widgets kan merkes «skjul på delte skjermer».

## NestSlate Sources

Alt hentes av bakgrunnsjobber på serveren, caches og skyves til skjermene. Nøkler og private kalenderlenker forlater aldri serveren, og 20 skjermer gir ett kall.

| Kilde | Widget | Hentes fra | Intervall | Merknad |
|---|---|---|---|---|
| Yr / MET Norway | Vær | Locationforecast 2.0, Sunrise 3.0 | 30 min, følger `Expires` | Krever identifiserende User-Agent |
| Kalender (ICS) | Kalender | iCal-lenke, CalDAV | 15 min | Private lenker lagres kryptert |
| Google / Microsoft 365 | Kalender | Google Calendar API, Microsoft Graph | Push eller 10 min | OAuth per familiemedlem |
| Søppeltømming | Tømming | Kommunale ICS-feeder og API-er | 1 gang per døgn | Start med ICS + 2–3 kommuner |
| Strømpriser | Strømpris | hvakosterstrommen.no, ENTSO-E | Time for time | Prisområde NO1–NO5 |
| Kollektivtrafikk | Avganger | Entur Journey Planner (GraphQL) | 30 s når skjermen er aktiv | Krever `ET-Client-Name` |
| Smarthus | Smarthus | Home Assistant, Homey, MQTT | Sanntid via relé | Langtidstoken, lokal agent ved behov |
| Handleliste og gjøremål | Lister | Internt | Sanntid | Krysses av i portalen; skjermen viser fremdrift per person |
| Nyheter og bilder | Nyheter, Bilder | RSS, opplastede album | 15 min | Bilder skaleres for skjermen |

Kildene ligger i `src/NestSlate.Sources` (`MetWeatherSource`, `IcsSource`, `PlaceSearch`); arbeideren (`SourceRefreshWorker`) henter det som er forfalt og lagrer `SourceSnapshot`. Se beslutningen «Kilder: Yr, kalender og tømming».

## Arkitektur

| Lag | Innhold |
|---|---|
| Klienter | Portal (Angular: Studio + Admin), Display (Angular PWA), mobil via portalen |
| API | ASP.NET Core (.NET 10), cookie/OIDC for brukere, token for skjermer; SignalR `DisplayHub` |
| Applikasjon | Kommandoer og spørringer via egen tynn dispatcher; outbox i samme transaksjon |
| Bakgrunn | Workers henter kilder og bygger tavle-pakker per skjerm |
| Lagring | MySQL 8.4 via EF Core 10 (Oracles provider); cache i minne, Redis ved flere noder |
| Eksternt | MET, Entur, strømpris, ICS, Google, Microsoft, Home Assistant, Homey |

- Skrivesiden går gjennom kommandoer med domenelogikk og validering; lesesiden bygger ferdige tavle-pakker per skjerm. En skjerm gjør ett kall for å tegne hele tavla.
- Domenehendelser skrives til en outbox-tabell i samme transaksjon og publiseres av en bakgrunnstjeneste, så ingen tilbaketrekking går tapt ved restart.
- Egen dispatcher i stedet for MediatR (kommersiell lisens fra v13): `src/NestSlate.Application/Abstractions`.

## Datamodell

Alle tabeller med familieinnhold har `FamilyId`, og EF Core får et globalt filter på den.

| Tabell | Viktige felt | Formål |
|---|---|---|
| User | Id, Email, DisplayName, Locale, IsSuperAdmin | Konto (Identity, eksterne innlogginger) |
| ChildProfile | FamilyId, Name, Color, Avatar | Barn uten innlogging |
| Family | Id, Name, OwnerId, TimeZone, Locale, Address | Grensen for alle data |
| FamilyMember | FamilyId, UserId, Role, Permissions | Medlemskap og rettigheter |
| Invitation | FamilyId, Email, TokenHash, ExpiresAt | Invitasjon via e-post |
| Dashboard | Id, FamilyId, Name, Layouts (JSON) | Tavle med oppsett per skjermtype |
| WidgetInstance | DashboardId, Type, SourceConnectionId, Config (JSON), Position | En plassert widget |
| FamilySource | FamilyId, Kind, Name, UrlProtected, Host | Familiens ICS-lenke, kryptert |
| SourceSettings | MetContact | Siteadministratorens kontakt til MET |
| SourceSnapshot | Key, Data (JSON), FetchedAtUtc, NextFetchAtUtc, Error | Siste hentede data, delt per nøkkel |
| PairingSession | Id, CodeHash, SecretHash, ExpiresAt, ApprovedBy | Kortlivet QR-sesjon |
| Device | Id, FamilyId, DashboardId, Name, TokenHash, LastSeen, RevokedAt | Tilkoblet skjerm |
| OutboxMessage | Id, Type, Payload, OccurredAt, ProcessedAt | Hendelser som skal publiseres |
| AuditLog | FamilyId, ActorId, Action, At | Hvem gjorde hva |

Implementert så langt: `Family`, `FamilyMember`, `Invitation`, `Device`, `PairingSession`, `Dashboard` (widgets som JSON-kolonne).

## Språk

- **Angular:** Transloco med `nb.json` og `en.json`, bytte uten ny innlasting, ICU for flertall; datoer og tall via Angular-locale `nb`/`en`. Sortering med `Intl.Collator` etter brukerens språk.
- **.NET:** ressursfiler for e-post, validering og feilmeldinger. Språk fra brukerprofilen, deretter `Accept-Language`. API-et returnerer koder der det går.
- **Skjermen:** eget språk og egen tidssone per skjerm. Yr-symbolkoder oversettes til egen tekst.

## Designsystem

Fargene i husmerket har fast betydning overalt (app, skjerm, e-post):

| Farge | HEX | Brukes til |
|---|---|---|
| Navy | `#202D45` | Tekst, struktur |
| Slate-lilla | `#7540AC` | Primærhandling |
| Indigo | `#5041D7` | Valgt, fokus |
| Korall | `#FB7657` | Strøm, varsler |
| Vær | `#FFB954` | Vær |
| Kalender | `#408EF1` | Kalender |
| Tømming | `#15977F` | Tømming, OK |
| Agenda | `#8C71E2` | Lister, gjøremål |
| Natt | `#101827` | Skjermbakgrunn |

- Typografi: Plus Jakarta Sans. På skjerm skaleres alt etter bredden; ingen tekst under 24 px på 1080p sett fra tre meter.
- Dag/natt: mørkt tema og dempet lys etter solnedgang (MET Sunrise for familiens adresse) eller etter tidsplan.
- Døgnskjermer: innholdet flyttes noen piksler hvert kvarter mot innbrenning, klokke uten sekunder, ett skifte per oppdatering.

## Veikart

**Fase 1 – Kjernen**
- Første oppstart i nettleseren, passnøkler og valgfri e-postkode (ferdig)
- Admin: valgfri e-postserver med kryptert passord (ferdig)
- Roller, familier og invitasjoner med lenke eller QR (ferdig)
- NestSlate Connect med tilbaketrekking, token-rotasjon hver 30. dag og varsel om ny skjerm (ferdig)
- Studio med rutenett og fire widgets: klokke, vær, kalender (ICS), tømming (ferdig, også soloppgang og solnedgang og Min Renovasjon med egen nøkkel fra Norkart; CalDAV er utsatt)
- Display som PWA, norsk og engelsk, med eget språk og egen tidssone per skjerm (ferdig)
- Admin for SuperAdmin (ferdig: oversikt, databaseoppdatering, e-post, kilder og familieadministratorer)

**Fase 2 – Hverdagen**
- Strømpris og kollektivtrafikk, med strømstøtte og Norgespris (ferdig)
- Handleliste og gjøremål, avkryssing i portalen (ferdig), beskjeder med utløpstid (ferdig), merkedager (ferdig) og nattmodus per skjerm (ferdig)
- Google- og Microsoft 365-kalender (utsatt: krever app-registrering hos leverandørene)
- Flere oppsett per tavle for deler av døgnet (ferdig), dag/natt-modus (ferdig som nattmodus per skjerm)
- Varsel ved ny enhet (ferdig for skjermer); Vipps Login og Google/Apple/Microsoft-innlogging er utsatt (se beslutninger)
- Automatisk oppdatering fra GitHub Releases med sikkerhetskopi og tilbakerulling (ferdig: Windows/IIS og Linux/systemd; første utgivelse krever utgivelsesnøkkel)

**Fase 3 – Smarthus**
- Home Assistant og Homey: status og enkle brytere
- Rotasjon mellom flere tavler (ferdig: inntil fem tavler per skjerm, i takt etter klokka)
- Bilder og bursdager
- Widget-SDK for tredjeparter
- Native innpakning for TV ved behov

## Risiko

- **TV-nettlesere** (Tizen, webOS) kjører eldre Chromium: Display bygges med lav målversjon og testes tidlig på ekte apparater.
- **Personvern på delte skjermer:** «skjul på delte skjermer» per widget og egne tavler per rom. (Løst: private widgeter og skjermer i fellesrom, filtrert på serveren.)
- **Kvoter hos kilder:** MET og Entur krever identifiserende klient-header og at cache-regler følges; sentral henting gjør det enkelt.
- **Søppeltømming** har ingen felles nasjonal API.
