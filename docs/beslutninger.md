# Beslutninger

Nyeste først. Hver beslutning har dato, hva som ble bestemt og hvorfor.

## 2026-12-11 – Ukemeny (middagsplan)

**Bestemt:** Ny side «Middag» i portalen der alle familiemedlemmer skriver middag per dag, én uke om gangen (mandag
først, ISO-ukenummer). Lagres i `Meals` (én rad per familie og dato, maks 100 tegn); tom tekst fjerner dagen. Datoer
fra 60 dager tilbake til ett år fram; eldre rader ryddes når noen planlegger. Ny widget `menu` (min. 2×2) får middagene
fra i går til to uker fram, og skjermen velger «i dag» i familiens tidssone, slik at den skifter ved midnatt uten nytt
kall. Skjermene får beskjed med en gang en dag endres.

**Hvorfor:** Middagsplanen er det familien oftest spør om på kjøkkenet. Alle medlemmer kan skrive, som i lister og
beskjeder, fordi det er hverdagsinnhold og ikke oppsett.

## 2026-12-11 – Kjøkkentimer

**Bestemt:** Ny widget `timer` (min. 2×2) med opptil seks hurtigknapper (1–60 min) og et valgfritt navn, satt i Studio.
Timeren lever bare på skjermen: tilstanden holdes i en tjeneste per side (ikke i widgeten), lagres i `localStorage`
og sendes aldri til serveren. Den teller videre når rotasjonen viser en annen tavle og overlever omlasting. Når tiden
er ute blinker flisen og skjermen piper (Web Audio, låst opp av trykket som starter timeren) i ett minutt eller til
noen trykker «Ferdig». Maks 12 timer.

**Hvorfor:** En timer er lokal og kortlivet; å synkronisere den mellom skjermer ville kreve servertilstand og gi lite.
Lyd i nettlesere krever et brukertrykk, og det har vi alltid når timeren startes.

## 2026-12-11 – Beskjeder via webhook

**Bestemt:** Familieadministratorer lager webhooks (maks 10 per familie) under Beskjeder. Hver har et navn og et
tilfeldig token (32 byte) som vises én gang; bare SHA-256 lagres (`MessageHooks`). `POST /api/hooks/messages` med
`Authorization: Bearer`, eller `POST /api/hooks/messages/{token}` for verktøy som ikke kan sette headere. Innhold er
ren tekst eller JSON (`text`, `minutes`); maks 4 kB, 30 kall i minuttet per adresse. Beskjeden lagres som en vanlig
familiebeskjed med `Via` = webhookens navn (vises som avsender), `AuthorId` = den som lagde webhooken, varighet 1 time
som standard (1 min–7 døgn). Samme tekst fra samme webhook erstatter den som fortsatt vises. Skjermene får beskjed
med en gang. Feil token gir 401 uten forklaring.

**Hvorfor:** Gjør Homey (og alt annet) i stand til å si fra på tavla uten nye integrasjoner. Token i adressen er
mindre trygt enn header, men mange flytkort kan ikke sette headere; adressen vises bare én gang og kan fjernes.

## 2026-12-11 – Nyheter fra RSS/Atom

**Bestemt:** En nyhetsstrøm er en familiekilde av typen `Feed`, lagt til av familieadministrator som kalender- og
avfallslenker (lenken kryptert, bare verten vises). Workeren henter den hvert 20. minutt gjennom `SafeHttp` (ingen
private adresser, maks 2 MB) og lagrer opptil 20 overskrifter som snapshot. XML leses uten DTD og eksterne entiteter;
titler og ingresser gjøres til ren tekst, og bare http(s)-lenker beholdes. Widgeten `news` peker på én strøm og viser
én sak i fokus om gangen (20 s), med QR-kode til saken på ruter som er minst 4 × 2.

**Hvorfor:** Samme mønster som ICS gir samme sikkerhet og ingen ny innstilling hos siteadministrator. En skjerm på
veggen kan ikke klikkes, så QR-koden er måten å lese videre på.

## 2026-12-11 – Smarthjem: Homey og Home Assistant, styring per skjerm

**Bestemt:**
- En familie kobler til Homey Pro (lokal Web API, API-nøkkel som `Authorization: Bearer`) og/eller Home Assistant
  (REST, langtids-token). Én tilkobling per system og familie (`SmartHomeConnections`).
- Bare familieadministratorer kobler til. Nøkkelen prøves mot systemet før den lagres, krypteres med
  `ISecretProtector` (formål `smarthome`) og sendes aldri tilbake til nettleseren.
- Serveren spør systemet direkte og live (ingen worker-jobb), med 15 s hurtigbuffer per tilkobling, slik at mange
  skjermer gir én forespørsel. Adressen må være http/https uten brukernavn, passord, spørring eller fragment.
- Klienten tillater privat nett og localhost (Home Assistant kjører ofte på samme maskin), men ikke link-local
  (169.254.x, sky-metadata), multicast eller «any», følger ikke omdirigeringer, og gir opp etter 8 s.
- Homey uten lokale API-nøkler (Homey Pro Early 2019) kobles via Athom-konto, slik Athoms egen `homey-api` gjør det:
  OAuth2-kode → tokens (`POST api.athom.com/oauth2/token`, klienten i Basic-header) → Homeyen på kontoen som har
  adressen (`GET /user/me`, eller den eneste) → delegeringstoken (`POST /delegation/token?audience=homey`) → sesjon på
  Homey (`POST /api/manager/users/login`). Klient-ID, klienthemmelighet, fornyingstoken, Homey-ID og sesjon lagres
  kryptert i samme felt som en API-nøkkel (JSON). Når Homey avviser sesjonen, lages en ny fra fornyingstokenet og
  lagres, én om gangen per tilkobling. Det som tastes inn før innloggingen, ligger i en kryptert HttpOnly-cookie i
  ti minutter (aldri i en adresse); retur krever samme state og samme innloggede administrator. Callback er
  portalens egen side `/smarthome/homey/callback`.
- Widgeten `smartHome` lagrer valgte referanser (`homey:{enhet}:{capability}` eller `ha:{entity_id}`), maks 12.
- Skjermen styrer bare når en familieadministrator har krysset av «Kan styre smarthjemmet» (`Device.AllowControl`,
  av som standard). Serveren sjekker da også at referansen står i en synlig smarthjem-widget på skjermens tavler
  (privatfilter og rotasjon tatt med), og spør systemet selv om den er en vanlig av/på-bryter. Bare lys, stikkontakter,
  vifter og brytere kan slås av og på; låser, alarmer, termostater og alt annet vises bare. Begrenset til 30 kall per
  minutt per adresse.

**Hvorfor:** Eieren har Homey og vil se og styre lys fra tavla, men en skjerm i gangen kan brukes av hvem som helst
som står foran den. Derfor er styring et bevisst valg per skjerm, tatt av en administrator, og begrenset til ting som
er ufarlige å slå av og på. At familieadministratorer kan få serveren til å kontakte en adresse i lokalnettet er en
kjent avveining (SSRF-flate): det kreves administratorrolle, svaret vises aldri rått, og link-local er sperret.

## 2026-12-10 – Familiebilder og bilde-widget

**Bestemt:**
- **Filer på disk, ikke i databasen:** `{DataPath}/photos/{familie}/{bilde}.jpg`. Filnavnene lages bare av id-er, så ingenting fra brukeren blir en del av en sti. Tabellen `FamilyPhotos` holder hvem, når og størrelse. Sikkerhetskopi av datamappa tar med bildene.
- **Nettleseren gjør bildet klart:** portalen skalerer ned til lengste side 1920 px og koder om til JPEG (kvalitet 0,85) før opplasting. Da forsvinner EXIF, også GPS-posisjon, og serveren trenger ikke noe bildebibliotek (ImageSharp har en lisens vi ikke vil binde oss til).
- **Serveren stoler ikke på nettleseren:** den godtar bare ekte JPEG (sjekker markører og leser størrelsen fra rammehodet), høyst 2 MB, lengste side høyst 4096 px, og høyst 200 bilder per familie. Bilder sendes alltid som `image/jpeg` med `nosniff` og `Cache-Control: private`.
- **Opplasting som rå `image/jpeg`:** det er ikke en type et skjema på en annen nettside kan sende uten å spørre først (CORS), så innloggingen kan ikke misbrukes på tvers av sider.
- **Hvem:** alle medlemmer kan legge til. Den som la til og familieadministratorer kan fjerne.
- **Skjermene** henter bildet med sin egen nøkkel (`/api/display/photos/{id}`) og bare når en av tavlene de viser har en bilde-widget de har lov til å vise. En skjerm i fellesrom får altså ingen bilder fra en privat bilde-widget. Bildene vises via `blob:`-adresser, og noen få holdes i minnet.
- **I takt etter klokka**, som rotasjonen: skjermer side om side viser samme bilde. Tid per bilde er 10 s til 15 min (standard 30 s). Bildet fyller ruten, eller vises helt.
- **HEIC** fra iPhone kan bare leses av Safari. Andre nettlesere gir en tydelig feilmelding.

**Hvorfor:** familiebilder er det mange vil ha på en kjøkkenskjerm, og en løsning som er enkel å drifte (filer på disk, ingen avhengigheter) passer for egen drift.
## 2026-12-10 – Stjerner for gjøremål

**Bestemt:**
- **Én stjerne per ferdig gjøremål** som er gitt til noen, til den det er gitt til. Det finnes ingen poengverdier per gjøremål, så det er ingenting å krangle om.
- **Gjøremål for «alle» gir ingen stjerne.** Den som krysser av i portalen er ofte en forelder, ikke den som gjorde jobben.
- **Egen logg (`StarAwards`):** stjernene blir værende når ferdige gjøremål ryddes bort eller lista slettes. Fjernes avkrysningen, forsvinner stjernen. Samme gjøremål gir aldri mer enn én stjerne.
- **Ukas stjerner:** skjermen viser stjerner siden mandag kl. 00 i familiens tidssone, så hver uke starter på null. Loggen beholdes, så en månedsoversikt kan komme senere.
- **På oppgave-widgeten**, som ★ N bak hver person. Det kan skrus av per widget i Studio («Vis ukas stjerner», på som standard).

**Hvorfor:** barna ser at innsatsen teller, uten at foreldrene må føre regnskap.

## 2026-12-10 – Personvern på skjermer i fellesrom

**Bestemt:**
- **To valg som virker sammen:** en widget kan merkes **privat** i Studio (`"private": true` i innstillingene), og en skjerm kan merkes som **står i et fellesrom** (`Devices.SharedSpace`). En skjerm i fellesrom viser aldri private widgeter, på noen tavle, i noe oppsett eller i rotasjonen.
- **Filtreres på serveren:** `GetDisplayBoard` tar bort private widgeter og leser ikke dataene deres, så ingenting privat når skjermen, heller ikke i nettverkstrafikken. Uleselige innstillinger regnes som private.
- **Av som standard:** ingen widget er privat og ingen skjerm står i fellesrom før noen velger det, så ingenting forsvinner uventet.
- **Hvem:** som for valg av tavle. Familieadministratorer og den som koblet til skjermen kan endre fellesrom; alle som kan redigere tavla kan merke widgeter private. Vernet er mot gjester foran skjermen, ikke mot familiemedlemmer, som ser det samme i portalen.
- **Per oppsett:** hvert tidsoppsett har sine egne widgeter, så «privat» merkes i hvert oppsett der widgeten finnes. Hjelpeteksten i Studio sier det.
- **Hull i stedet for flytting:** en skjult widget etterlater en tom plass i rutenettet. Tavla flyttes ikke rundt.

**Hvorfor:** beskjeder, gjøremål og kalender hører hjemme på kjøkkenet, men ikke nødvendigvis i gangen når det kommer gjester. Planen nevnte dette som en risiko.

## 2026-12-10 – Rotasjon mellom tavler per skjerm

**Bestemt:**
- **Rotasjonen hører til skjermen, ikke tavla:** en skjerm har fortsatt én hovedtavle, og kan i tillegg veksle med inntil fire andre av familiens tavler (fem i alt). Samme tavle kan rotere på én skjerm og stå fast på en annen.
- **Én tid for hele rotasjonen**, 10 sekunder til en time; portalen tilbyr 15 s – 60 min. Hver tavle velger fortsatt sitt oppsett for tiden på døgnet.
- **Turen regnes fra klokka**, ikke fra når skjermen startet: skjermer ved siden av hverandre bytter samtidig, og en skjerm som laster på nytt havner der de andre er.
- **Alt i ett svar:** `GET /api/display/board` har med alle tavlene i rotasjonen og data for alle, så skjermen bytter uten å spørre serveren, også uten nett. Kilder for tavler i en rotasjon hentes som for hovedtavler.
- **Lagres som JSON** på skjermen (`Devices.Rotation`), som oppsettene. Sletter man en tavle, tar neste tavle i rotasjonen over som hovedtavle.
- **Hvem:** familieadministratorer og den som koblet til skjermen, som for valg av tavle.
- **Små prikker** nederst på skjermen viser hvor i rotasjonen den er.

**Hvorfor:** en gangskjerm kan vise klokke og kalender, så strøm og buss, uten at én tavle må romme alt.
## 2026-12-10 – Farevarsel og luftkvalitet i vær-widgeten

**Bestemt:**
- **En del av været, ikke egne kilder:** værkilden henter også MetAlerts (`metalerts/2.0/current.json`) og METs luftkvalitetsvarsel for samme punkt, og legger dem i værdataene (`alerts`, `air`). Ingen ny nøkkel, ingen ny innstilling.
- **Beste forsøk:** feiler et av de to kallene, vises været uten dem.
- **Bare farevarsler for land** (ikke kyst og hav), som gjelder nå eller kommer, de mest alvorlige først, høyst tre. Skjermen viser navnet på sitt eget språk fra METs `event`; ukjente typer heter bare «Farevarsel».
- **Luftkvalitet i fire klasser** som luftkvalitet.info (AQI under 2, 3, 4 og over). Den vises bare når den nå eller i løpet av tolv timer er verre enn «lite».
- **Farge aldri alene:** hvert varsel har et merke og et navn, og fargene kommer fra paletten (gult → `--ns-weather`, oransje → `--ns-orange`, rødt → `--ns-coral`).
- **En vanlig dag viser ingenting**, så widgeten ser ut som før.

**Hvorfor:** et farevarsel er det viktigste været kan si, og MET gir det fritt med samme vilkår som værvarselet.

## 2026-12-10 – Min Renovasjon med siteadministratorens egen nøkkel

**Bestemt:** Min Renovasjon støttes, men bare med en nøkkel siteadministratoren selv får fra Norkart og legger inn i Admin → Kilder.
- **Ingen innebygd nøkkel.** Norkart har ikke noe åpent API. Nøkkelen andre integrasjoner bruker er hentet ut av Norkarts egen app, og den legger vi ikke i et offentlig repo.
- **Nøkkelen er en hemmelighet:** lagres kryptert med `ISecretProtector`, vises aldri igjen, sendes bare som header fra Workers. Loggen sier bare at den ble satt eller fjernet, og av hvem.
- **Adressen finnes i Kartverkets åpne adresseregister** (`ws.geonorge.no/adresser`), så familien slipper å kjenne gatekoden. Søket krever innlogging, er hastighetsbegrenset og sender bare søketeksten.
- **En adresse er en vanlig tømmekilde:** den lagres som lenken til adressens tømmekalender hos Norkart (kryptert som andre lenker), og Workers legger på nøkkelen når den henter. Widgeten, stabler og «innen dager» virker uendret. Hentes hver tolvte time.
- **Uten nøkkel** kan ingen adresse legges til, og eksisterende adresser viser «Min Renovasjon er ikke satt opp». ICS-lenker virker som før.

**Hvorfor:** Min Renovasjon dekker rundt 200 kommuner og er det familiene kjenner, men vi kan ikke distribuere en nøkkel vi ikke har fått. Med egen nøkkel er det siteadministratoren som har avtalen med Norkart.

## 2026-12-10 – Automatisk oppdatering: egen tjeneste, signerte pakker, Windows og Linux

**Bestemt:** automatisk oppdatering bygges som forslaget fra 2026-12-09, med disse avklaringene:
- **Egen tjeneste, `NestSlate.Updater`:** Windows-tjeneste (LocalSystem) ved siden av IIS, eller systemd-enhet (root) på Linux. Plattformforskjellen ligger bare i hvordan NestSlate stoppes og startes: `app_offline.htm` og tjenesten `nestslate-workers` på Windows, `systemctl stop/start nestslate-api nestslate-workers` på Linux. Alt annet er felles kode.
- **API-et får ingen nye rettigheter.** Admin skriver bare en forespørsel (`{DataPath}/update/request.json`) og leser status (`status.json`). Tjenesten stoler ikke på noe i forespørselen utover handlingen: den installerer bare den nyeste utgivelsen, og bare hvis versjonen er den Admin viste.
- **Pakkene signeres** med ECDSA P-256 over SHA-256. Den offentlige nøkkelen bygges inn i tjenesten (`src/NestSlate.Updater/release-key.pem`), den private ligger bare hos eieren (`build/new-release-key.ps1`, utenfor repoet). Uten nøkkel installeres ingenting. Signaturen sjekkes før noe på serveren røres.
- **Aldri automatisk installasjon:** tjenesten sjekker GitHub hver sjette time, men installerer bare når siteadministratoren trykker (to ganger). Ingen omstart midt i middagen.
- **Sikkerhetskopi før hver oppdatering:** forrige versjons filer, og databasen med `mysqldump` hvis det finnes (passordet i en midlertidig fil, aldri på kommandolinjen). De tre siste beholdes.
- **Tilbakerulling:** svarer ikke `/health` innen to minutter etter start, legges forrige versjon tilbake.
- **Migreringer kjøres ikke av tjenesten.** Databaseoppdatering skjer fortsatt i Admin med en DDL-konto, som bestemt 2026-12-09. Det er derfor nye versjoner må tåle å starte mot en database som mangler de nyeste migreringene.
- **Én nettside kjører alt:** i en utgivelse serverer API-et portalen på `/` og NestSlate Display på `/display/` fra `wwwroot`. Ett IIS-nettsted eller én nginx/Caddy-blokk holder.
- **Felles datamappe** (`{root}/data`) for API, workers og tjenesten: databaseinnstillinger, nøkler, oppsettkode og oppdateringsstatus. Hver dels `appsettings.Production.json` peker dit og byttes aldri ut ved oppdatering.
- **Repoet må være offentlig** når første utgivelse lages; tjenesten bruker ikke token.
- **Tjenesten oppdaterer ikke seg selv.** En ny versjon av den installeres ved å kjøre installasjonsskriptet på nytt.

**Hvorfor:** familier som drifter selv skal kunne oppdatere uten å kunne IIS eller systemd, og en kompromittert GitHub-konto eller nedlasting skal ikke kunne få servere til å kjøre annen kode. Webhotell uten egne tjenester støttes ikke; der må oppdatering gjøres for hånd.

## 2026-12-10 – Innlogging med Google, Microsoft, Apple og Vipps er utsatt

**Bestemt:** vi bygger ikke innlogging med Google, Microsoft, Apple eller Vipps nå. Passnøkler og valgfri e-postkode er fortsatt måtene å logge inn på. Google- og Microsoft-kalender er utsatt av samme grunn.

**Hvorfor:**
- **Google og Microsoft:** hver installasjon måtte selv registrert en app hos hver leverandør, med tilbakeadresse på HTTPS og eget domene. Microsoft-hemmeligheten må i tillegg fornyes minst hvert andre år.
- **Apple:** krever betalt utviklermedlemskap.
- **Vipps:** krever en avtale med organisasjonsnummer.

Det er mer oppsett enn de fleste som driver NestSlate hjemme vil bruke tid på.

**Også utsatt:** CalDAV i kalenderen. De fleste kalendertjenester, også iCloud og Nextcloud, gir en ICS-lenke, og den virker allerede.

**Hvis det tas opp igjen:** leverandørene settes opp i Admin, med hemmeligheten kryptert. En ekstern konto kobles bare til en eksisterende bruker fra kontosiden, aldri automatisk via e-postadressen. Siteadministratoren bruker fortsatt bare passnøkkel.

## 2026-12-10 – Flere oppsett per tavle

**Bestemt:**
- **Oppsett:** en tavle har sitt eget oppsett («Hele dagen») og høyst 3 til. Hvert har navn og et tidsrom i halvtimer, og tidsrommet kan gå over midnatt. Skjermen viser det første oppsettet der tidsrommet omfatter dens egen klokke, i skjermens tidssone, og ellers tavlas eget. Skjermen bytter selv og sjekker hvert halve minutt, også uten nett. Den får data for alle oppsett på en gang.
- **Lagring:** widgets i et oppsett kontrolleres som tavlas egne, og widget-ID-er er unike på tvers av hele tavla. Oppsettene lagres som JSON i `Dashboards.Layouts`.
- **Studio:** du velger oppsett i en egen linje over tavla. Et nytt oppsett starter som en kopi av det du ser, med nye ID-er, og heter «Kveld», 17–22. Navn og tid endres der, og «Fjern oppsett» tar deg tilbake til tavlas eget.

**Hvorfor:** familien vil ha en annen tavle om kvelden, for eksempel middag og morgendagen i stedet for avganger, uten å bytte tavle på skjermen. Nattmodusen per skjerm dekker natta, så her trengs bare deler av døgnet.

## 2026-12-10 – Strømstøtte og Norgespris

**Bestemt:** hver strømwidget velger i Studio hva familien betaler, og viser den prisen, med eller uten mva:
- **Spotpris:** som før, og standard.
- **Spotpris med strømstøtte:** staten trekker fra sin andel av timeprisen over terskelen.
- **Norgespris:** fast pris i stedet for spotpris. Søylene blir flate, og verken «billig nå» eller billigste time vises, siden timen ikke betyr noe for prisen.

Satsene ligger hos siteadministratoren i Admin → Kilder, og angis i øre uten mva. Utgangspunktet er satsene for 2026: terskel 77 øre, 90 % og Norgespris 40 øre. Serveren sender satsene med strømprisene, så alle skjermer regner likt og en ny sats virker uten ny versjon. Nettleie og avgifter er ikke med.

**Hvorfor:** familien vil se det de faktisk betaler. Satsene endres av regjeringen, som regel ved nyttår, og eieren ville kunne justere dem selv i stedet for å vente på en ny versjon.

## 2026-12-10 – Token-rotasjon og varsel om ny skjerm

**Bestemt:**
- **Rotasjon:** en skjerm får nytt token hver 30. dag. Statusen sier `tokenDue`, og skjermen henter et nytt med `POST /api/display/token` (rate-begrenset) og lagrer det. Serveren lagrer bare hashen som `PendingTokenHash`. Det gamle tokenet virker til skjermen kaller med det nye; da blir det nye gjeldende, og det gamle avvises for godt. Mister skjermen svaret, har den fortsatt et token som virker og prøver igjen ved neste kall. Et nytt token som ikke er tatt i bruk, erstattes av det neste. Tilbaketrekking fjerner også et ventende token. Eksisterende skjermer regnes som utstedt da de ble koblet til.
- **Varsel:** når noen kobler til en skjerm, får familiens andre administratorer en e-post med navnet på skjermen, hvem som koblet den til og en lenke til skjermlista. Det skjer bare når e-post er satt opp; en feil i utsendingen stopper aldri tilkoblingen og logges uten mottakere. I portalen er skjermer som er koblet til den siste uka merket «Ny», med hvem som gjorde det.

**Fortsatt utsatt:** lås etter 24 t uten kontakt, og egne varsler i appen (utover «Ny»-merket).

**Hvorfor:** et token som har ligget i `localStorage` i årevis bør ikke gjelde for alltid, og en ukjent skjerm (en QR-kode byttet ut i gangen) skal bli lagt merke til. Ordningen med to gyldige token til det nye er brukt, gjør at en skjerm aldri låses ute av et brudd på nettet.

## 2026-12-10 – Stablede widgets med prioritet

**Bestemt:** widgets som ligger på nøyaktig samme ruter er en stabel, med høyst 4 kort. Ellers er overlapp fortsatt ikke lov. Rekkefølgen på tavla er prioriteten, og den stilles i Studio. Kort som kan være tomme er handleliste, oppgaver, beskjeder, merkedager, renovasjon og kalender. De vises når de har noe å vise, og har flere noe, veksler de hvert 15. sekund. Har ingen noe, vises kortene som alltid har noe (klokke, vær, strøm og avganger), og ellers det siste kortet. En plass er altså aldri tom. Skjermen avgjør dette selv ut fra dataene den allerede har, i familiens tidssone. Hva som teller som innhold:
- **Handleliste:** noe igjen å kjøpe.
- **Oppgaver:** noe ugjort.
- **Beskjeder:** en som ikke har gått ut.
- **Kalender:** en hendelse i dag.
- **Merkedager:** én innen `withinDays`, som er 7 hvis ikke annet er valgt.
- **Renovasjon:** en tømming innen `withinDays`, som er 1 (i dag eller i morgen) hvis ikke annet er valgt.

Grensene kan justeres per widget i stabelen. En stabel flyttes og endrer størrelse samlet.

**Hvorfor:** eieren ønsket at en tom handleliste skal vike for en annen widget og ta plassen tilbake når noe legges på den, og at kort som har innhold samtidig skal veksle. Stabelen trenger ingen ny lagringsmodell, bare en regel for samme ruter, så eksisterende tavler virker uendret.

## 2026-12-10 – Handlelister og oppgavelister

**Bestemt:** familieadministratorer lager og sletter lister, enten handleliste eller oppgaveliste. Alle medlemmer legger til, krysser av og fjerner ting, og avkryssing skjer bare i portalen. På skjermen er listene bare til å se på, så ingen kan endre dem ved å trykke på en skjerm i gangen. Oppgaver kan gis til ett familiemedlem; de uten noen, og de som tilhører noen som har gått ut av familien, står under «Alle». Handle-widgeten viser det som er igjen. Oppgave-widgeten viser hver person som «Navn 3/5 › neste oppgave», og grønt «Ferdig» når alt er gjort. «Fjern avkryssede» rydder lista etter handling eller ved ny uke. Høyst 200 ting per liste. En widget peker på én liste (`listId`); en liste fra en annen familie, eller av feil type, gir «Velg en liste i Studio».

**Hvorfor:** eieren ønsket at avkryssing skal skje i portalen og at skjermen skal vise fremdrift per familiemedlem.

## 2026-12-10 – Merkedager: bursdager og nedtellinger

**Bestemt:** familieadministratorer legger inn bursdager (dag og måned, fødselsår valgfritt) og nedtellinger (én dato, fra i fjor til ti år fram). Alle medlemmer ser dem. Skjermen regner selv ut neste gang i familiens tidssone, så lista snur ved midnatt uten ny henting. 29. februar vises 28. februar i år som ikke er skuddår. En nedtelling forsvinner når dagen er passert; den slettes ikke. Dag og måned velges fra lister, ikke fra nettleserens datovelger, så skjemaet ser likt ut på alle språk.

**Hvorfor:** fødselsår er personopplysninger om barn, så bare administratorer kan legge dem inn, og det er valgfritt.

## 2026-12-10 – Beskjeder til skjermene

**Bestemt:** alle medlemmer kan legge ut korte beskjeder (høyst 200 tegn) i portalen, under «Beskjeder». En beskjed står til forfatteren eller en familieadministrator fjerner den; den går ikke ut av seg selv. Beskjed-widgeten viser de nyeste (høyst 8), den nyeste størst, med navn og tidspunkt. En flis på én rad viser bare den nyeste. Når en beskjed legges ut eller fjernes, henter alle familiens aktive skjermer tavla på nytt.

**Utløpstid (bestemt samme dag, etter ønske fra eieren):** en beskjed kan gjelde til den fjernes, i 1, 2 eller 4 timer, resten av dagen eller til en valgt dag (de neste 14) og halvtime, høyst ett år fram. Tidene velges i nettleserens egen tid. Når en beskjed ikke gjelder lenger, viser skjermen den dempet og overstreket med «Utløpt» under de andre. Et døgn etter slutt vises den ikke noe sted, og den slettes neste gang noen i familien legger ut en beskjed. Skjermen regner selv ut når en beskjed har gått ut, så det skjer i tide uten ny henting.

**Hvorfor:** beskjeder er familiens lapp på kjøleskapet. Alle skal kunne skrive, men ingen skal kunne fjerne andres beskjeder uten å være administrator.

## 2026-12-10 – Nattmodus per skjerm

**Bestemt:** hver skjerm har en nattinnstilling: *som om dagen*, *demp tavla* eller *bare en dempet klokke*, mellom to tider i skjermens egen tidssone. Natten kan gå over midnatt. Tidene velges i halvtimessteg og skrives alltid med 24 timer. Standard er av (22:00–06:00 er foreslått). Det er skjermen selv som avgjør om det er natt, så den bytter i tide også uten nett. Den dempede klokka flyttes litt nå og da mot innbrenning, akkurat som tavla.

**Hvorfor:** en skjerm som står på døgnet rundt i en gang eller på et soverom, lyser opp rommet og brenner inn.

## 2026-12-10 – Mindre widgets og ekte data i Studio

**Bestemt:**
- **Minstestørrelser:** klokke, vær, strømpris og tømming kan være 2×1 ruter, kalender og avganger 3×2. Serveren (`WidgetCatalog`) og klienten (`MIN_SIZE`) har de samme reglene.
- **Kompakt visning:** en flis som er én rad høy, har ingen overskrift og viser det viktigste på én linje: tid og dato, temperatur og vær, pris og nivå, eller neste tømming. Kildelinjen beholdes i kort form («MET Norge», «hvakosterstrommen.no»), fordi MET krever kreditering. Gløden i widgetens farge viser fortsatt hva slags widget det er.
- **Startstørrelse:** en ny widget legges inn i en størrelse der hele visningen får plass (`START_SIZE`). Er det ikke plass til det, brukes minstestørrelsen.
- **Ekte data i Studio:** lerretet tegner widgetene med samme komponent som skjermen (`WidgetContent`) og med data fra `POST /api/families/{id}/dashboards/preview`. Oppsettet sendes slik det står, også før det er lagret. Alle medlemmer kan spørre, siden alle medlemmer ser familiens skjermer. Kildene sjekkes mot familien på samme måte som for en skjerm.
- **Henting:** arbeideren henter også for tavler som er lagret det siste døgnet, så forhåndsvisningen fylles ut kort tid etter at du har lagret. Endringer som ikke er lagret, viser data som allerede finnes, ellers «Venter på data».

**Hvorfor:** med 3×2 som minimum ble en tavle fort full. Og en tavle bygges lettere når du ser resultatet mens du jobber.

## 2026-12-10 – Kalenderwidgeten kombinerer kalendere

**Bestemt:** hver kalenderwidget velger selv hvilke av familiens kalendere den viser, opptil fem, i Studio. Én skjerm kan derfor vise tre kalendere sammen, og en annen skjerm to andre. Hendelsene slås sammen og sorteres etter tid på serveren (`CalendarMerge`).
- **Farger:** kalender nr. 1–5 i widgeten får alltid `--ns-calendar`, `--ns-weather`, `--ns-waste`, `--ns-dark-accent` og `--ns-coral` (`CALENDAR_COLORS`), i den rekkefølgen de ble krysset av. Rekkefølgen er sjekket for fargeblindhet mot nattflisen, med minste ΔE 18,8. Farger gjenbrukes aldri, og derfor er grensen fem (`dashboard.too_many_calendars`).
- **Aldri bare farge:** med mer enn én kalender viser widgeten en forklaring med navnene, og hver hendelse har en prikk. Teksten beholder tekstfargen.
- **Lagring:** `sourceIds` i widgetens innstillinger. Tavler som er lagret før dette, har `sourceId` og leses fortsatt som én kalender. Søppeltømming har fortsatt én kilde.
- **Feil:** en kalender som feiler, viser feilen sin, mens de andre kalenderne fortsatt vises.

**Hvorfor:** familier har ofte flere kalendere (felles, skole, jobb), og skjermen på kjøkkenet trenger ikke vise det samme som skjermen i gangen.

## 2026-12-10 – Datoer og tall følger språket

**Bestemt:** datoer og tall skrives i formatet til språket som er valgt. Norsk bruker `nb-NO`, for eksempel `10.12.2026, 16:36`, ekte minustegn og mellomrom som tusenskille. Engelsk bruker `en-GB`. Portalen bruker `LocalDatePipe` og ikke Angulars `date`, siden `date` følger byggets ene lokale (en-US). Widgetene bruker `localeTag` og `wholeNumber`. Formater for maskiner (API, ICS, URL-er) er alltid invariante.

**Hvorfor:** en norsk side med «12/10/26, 4:36 PM» ser feil ut og kan leses som 12. oktober.

## 2026-12-10 – Portalen er et verktøy

**Bestemt:**
- **Alt unntatt visningen er verktøy.** Portalen (familie og Admin) har et fast arbeidsskall:
  - Sidemeny med familiens deler (Tavler, Skjermer, Kilder, Medlemmer), familiebytter, Admin for siteadministrator, og konto, språk og logg ut nederst.
  - En arbeidsflate med topptekst (tittel og handlinger) og paneler.
- **Vinduet scroller ikke.** En visning fyller høyden. Er det mer innhold enn plass, scroller panelet det står i, ikke siden. Skjemaer og detaljer står i et fast panel ved siden av lista.
- **Studio står alene** og fyller hele vinduet: verktøylinje, palett, lerret og inspektør. Lerretet skaleres til største 16:9-flate som får plass, så tavla alltid vises hel.
- **Dra inn fra paletten.** Widgets dras inn med vanlig HTML-dra-og-slipp. En markering viser hvor widgeten havner, og om den får plass. Den legges i minstestørrelse, sentrert under pekeren. Klikk (og Enter) legger den på første ledige plass, så det virker også uten mus.
- **Startsiden åpner arbeidet.** Har du en familie, åpnes tavlene til den du sist jobbet i. Siteadministrator går til Admin. Uten familie vises opprettelse eller beskjed om å vente på invitasjon.
- **Visningen (:4300) er utadvendt** og følger ikke dette mønsteret.

**Hvorfor:** eieren testet hele flyten og ville ha et arbeidsbilde uten scrolling. Veggskjermen er det eneste utadvendte, resten er arbeidsverktøy.

## 2026-12-09 – Strømpris og kollektivtrafikk

**Bestemt:**
- **Strømpris fra hvakosterstrommen.no** (åpent, uten nøkkel, krever kreditering). Lagres som NOK/kWh uten mva. per prisområde (`power:NO1`), i dag pluss i morgen når den er publisert (rundt kl. 13). Arbeideren ser etter morgendagens priser hver halvtime til de er der, og ellers ved midnatt. Widgeten legger på 25 % mva. (ikke i NO4) og viser øre/kWh. Mva. kan slås av per widget. Strømstøtte og Norgespris er ikke med ennå.
- **Kollektivtrafikk fra Entur:** stoppsøk (geocoder) og avganger (Journey Planner v3). Entur krever `ET-Client-Name`; som for MET setter siteadministratoren det i Admin › Kilder, og kollektivtrafikk er av til det er satt. Avganger hentes hvert minutt for stopp som vises, én gang per stopp (`transit:NSR:StopPlace:…`). Stoppsøket går gjennom vårt API.
- **Begge innstillingene er valgfrie:** MET-kontakt og Entur-klientnavn kan settes hver for seg, og tomt felt slår kilden av.
- **Søylediagrammet** for strømpris er én serie i strømfargen. Inneværende time er markert, og tallene står i tekst. Veggskjermen har ingen mus, så det er ingen hover. Avganger sier «forsinket», «innstilt» og «ca.» i ord, ikke bare i farge.

**Hvorfor:** to av de mest nyttige tingene på en veggskjerm, fra åpne norske kilder, med samme ansvarsmodell som været.

## 2026-12-09 – Eget navn, språk og tidssone per skjerm

**Bestemt:**
- En skjerm kan få eget navn, språk (nb/en) og tidssone. Tomt betyr «som familien», og familiens verdier brukes da.
- Bare IANA-tidssoner (for eksempel `Europe/Madrid`), slik at nettleseren på skjermen forstår dem.
- Samme regler som for å velge tavle: administratorer for alle skjermer, medlemmer for skjermer de selv koblet til. Skjermen får `board` over SignalR og leser status på nytt.
- Kildedata (kalenderdager og vær) leses fortsatt i norsk tid på serveren. Widgetene viser klokkeslett i skjermens tidssone.

**Hvorfor:** en skjerm på hytta i utlandet, eller i et rom der noen leser engelsk, skal ikke kreve en egen familie.

## 2026-12-09 – Admin › Oversikt og databaseoppdatering

**Bestemt:**
- **Oversikten viser bare tall og systemstatus:** versjon, kjøremiljø, MySQL-versjon, tilkobling (uten passord), om tabellene er oppdatert, antall kontoer, familier, tavler og skjermer (på nett siste 10 minutter), kilder med feil, siste henting, og om e-post og vær er på. Aldri familienavn, personer, tavler eller lenker: siteadministratoren drifter, men ser ikke inn i familiene.
- **Migreringer kjøres fra Admin** utenfor Development. Oversikten viser ventende migreringer, og siteadministratoren kjører dem med en MySQL-konto som kan endre tabeller (eller appkontoen hvis den kan). Kontoen brukes én gang, lagres aldri, og passordet tømmes i skjemaet. Loggen sier hvem som gjorde det og med hvilken konto, aldri passordet. Dette følger beslutningen om egen DDL-bruker.
- Tallene hentes ikke mens migreringer venter, fordi tabellene kan mangle; oversikten fungerer da likevel.

**Hvorfor:** en ny versjon med nye tabeller skal kunne tas i bruk uten kommandolinje, uten at appkontoen får mer rettigheter enn den trenger. Oppdateringstjenesten (foreslått over) kan senere gjøre det samme automatisk.
## 2026-12-09 – NestSlate Display som PWA

**Bestemt:**
- **Angulars service worker** (bare i produksjonsbygg) lagrer selve appen, så en skjerm starter uten nett etter første besøk. API og hub (`/api`, `/hubs`) går aldri via cachen; tavla og tokenet ligger fortsatt i local storage.
- **Oppdaterer seg selv:** skjermen spør etter ny versjon hver time og laster siden på nytt når den er klar. Ingen knapp å trykke på en vegg.
- **Skjermen holdes våken** med Screen Wake Lock så lenge den er koblet til, og låsen hentes på nytt når siden blir synlig igjen. TV-er uten API-et sover ikke uansett.
- **Mot innbrenning** flyttes tavla (og klokkeskjermen) maks 4 piksler hvert kvarter i en fast sløyfe.
- **Manifest:** fullskjerm, nattbakgrunn og ikoner fra `assets/ico`.

**Hvorfor:** en veggskjerm skal ikke trenge et menneske etter at den er koblet til.

## 2026-12-09 – Kilder: Yr, kalender og tømming

**Bestemt:**
- **MET-kontakten settes av siteadministratoren** i Admin → Kilder. NestSlate slippes fritt, og den som drifter en installasjon står selv ansvarlig for trafikken mot MET. Været hentes ikke før kontakten er satt. User-Agent: `NestSlate/1.0 (kontakt)`.
- **Bare det som vises, hentes.** Arbeideren henter data for tavler som en tilkoblet skjerm viser, og for tavler som er lagret i Studio det siste døgnet (se 2026-12-10, «Studio viser ekte data»), én gang per nøkkel (`weather:59.42,10.48` eller `source:{id}`), og deler resultatet. Været følger MET sin `Expires`, kalendere hentes hvert kvarter og tømming hver sjette time. Feil beholder siste gode data.
- **ICS-lenker er hemmeligheter.** De lagres kryptert med Data Protection, sendes aldri tilbake til nettleser eller skjerm (bare vertsnavnet vises) og logges aldri. Bare familieadministratorer legger til og fjerner.
- **Adressesperre ved henting:** etter DNS-oppslag og for hver omdirigering nektes denne maskinen, link-local (også 169.254.169.254), multicast og uspesifiserte adresser. Lokalnettet er tillatt, fordi selvhostede kalendere ofte bor der. Maks 2 MB og 20 sekunder.
- **Stedsøk via Kartverket** (stedsnavn-API-et, åpent uten nøkkel), gjennom vårt API så nettleseren ikke kaller ut. Koordinater rundes til to desimaler, så nærliggende tavler deler én henting.
- **Ical.Net** (MIT) leser ICS og utvider gjentakelser. Dager og flytende tider leses i norsk tid inntil familier utenfor Norge kommer.
- **Skjermen får dataene sammen med tavla** (`/api/display/board`) og henter på nytt ved hver kontrollrunde (30 s). Displayet kaller aldri kilder selv.

**Hvorfor:** færrest mulig kall mot gratis tjenester, ingen hemmeligheter ut av serveren, og en tavle som alltid viser noe.

## 2026-12-09 – NestSlate Studio og tavler

**Bestemt:**
- **Rutenett 12 × 8** som fyller skjermen, uten rulling. Én layout per tavle i første versjon; egne layouter per skjermtype kommer senere.
- **Hele layouten lagres samlet** som én JSON-kolonne og sjekkes som helhet: innenfor rutenettet, ingen overlapp, kjente widgets, minstestørrelser, innstillinger som JSON-objekt. Studio bruker de samme reglene, så den lager aldri noe serveren avviser.
- **Rettigheter:** familieadministratorer lager, endrer og sletter tavler; medlemmer ser dem. Hvilken tavle en skjerm viser, velger administratorer for alle skjermer og medlemmer for skjermer de selv koblet til.
- **Skjermer får `board` over SignalR** når tavla lagres eller byttes, og henter hele tavla i ett kall (`/api/display/board`).
- **Widget-innstillinger inneholder aldri hemmeligheter.** Nøkler og private lenker hører til kilder (neste steg).

**Hvorfor:** enkelt å forstå for familier, lett å validere, og én tavle tegnes med ett kall.

## 2026-12-09 – NestSlate Connect

**Bestemt:**
- **Skjermen får sitt token med en gang**, sammen med koden. Tokenet virker først når et familiemedlem godkjenner. Serveren lagrer bare SHA-256 av kode og token, så tokenet sendes aldri på nytt og ingen egen sesjonshemmelighet trengs (erstatter `SecretHash` i planen).
- **Koden:** 8 tegn uten 0/O/1/I, vist som `ABCD-EFGH`, gyldig 5 minutter, engangsbruk. Den gir ingen tilgang alene, bare lar et innlogget familiemedlem finne forespørselen. Rate-limit per adresse både for å hente kode og for å slå opp eller godkjenne.
- **Godkjenning:** alle medlemmer kan koble til en skjerm. Siden viser koden og nettleser/plattform fra skjermen og krever avkrysning for at koden stemmer (mot QR-bytte).
- **Tilbaketrekking:** administratorer kan koble fra alle skjermer, medlemmer de de selv koblet til. Serveren sender `revoked` og lukker forbindelsene; alle senere kall med tokenet avvises.
- **Skjermen** lagrer tokenet i `localStorage` (enklere enn IndexedDB og like godt beskyttet for et token som bare leser én tavle). Den tåler korte brudd og viser det den hadde.
- En skjerm kan kobles til uten tavle (`DashboardId` er valgfri) til Studio finnes.

**Utsatt:** rotasjon av enhetstoken hver 30. dag, varsel til familieadministrator om ny skjerm (krever varsler i appen), lås etter 24 t uten kontakt.

**Hvorfor:** færrest mulig hemmeligheter i omløp, og tilbaketrekking som virker selv om skjermen ikke samarbeider.

## 2026-12-09 – Familier og invitasjoner med lenke og QR-kode

**Bestemt:**
- **Roller:** plattformrollen FamilyAdmin (gitt av SiteAdmin) lar en person opprette familier. Inne i en familie er man Administrator eller Medlem; den som oppretter familien blir første administrator. En familie har alltid minst én administrator. SiteAdmin kan ikke bli med i familier og ser aldri familieinnhold.
- **Invitasjoner** deles som lenke og QR-kode, og sendes på e-post bare når e-post er satt opp. En lenke virker én gang, utløper etter 7 dager og kan trekkes tilbake. Bare SHA-256 av tokenet lagres; lenken vises én gang.
- **Godta:** ny konto lages med passnøkkel, eller man blir med som innlogget. Konto, passnøkkel og medlemskap lagres i én transaksjon. E-posten regnes som bekreftet bare når invitasjonen ble sendt til akkurat den adressen.
- En familie man ikke er medlem av svarer «finnes ikke» (404), så ingen kan prøve seg fram til andres familier.
- QR-koden tegnes som SVG i appen (biblioteket `qrcode`, MIT) i merkevarefargene.

**Hvorfor:** NestSlate skal virke uten e-post, og QR-kode er raskest når man sitter sammen.

## 2026-12-09 – Databasen settes opp i nettleseren

**Bestemt:** API-et starter uten database. Første steg i `/setup` spør etter MySQL-server, port, database, bruker og passord, tester tilkoblingen (bare MySQL 8.4 godtas) og lagrer i `database.json` i datamappen (`NestSlate:DataPath`, standard `App_Data`). Passordet krypteres med Data Protection; nøklene ligger i `{DataPath}/keys`, beskyttet med DPAPI for maskinen, så API og workers på samme server kan lese dem. Tilkoblingen tas i bruk med en gang, uten omstart.

- En valgfri administratorkonto oppretter databasen og tabellene én gang og lagres aldri; appkontoen trenger da bare å lese og skrive.
- `ConnectionStrings:NestSlate` i konfigurasjon vinner fortsatt og kan ikke endres fra nettleseren.
- Databasesteget tilbys **bare når ingen database er satt opp i det hele tatt**. En database som er nede (eller en fil som ikke kan leses) åpner det aldri igjen; API-et svarer `503 database.unavailable` til den er tilbake. Ellers kunne noen på nettverket peke NestSlate mot sin egen database etter en strømstans.
- `scripts/reset.ps1 -Database` glemmer databaseinnstillingene (databasen røres ikke).
- Workers leser samme fil og venter til en database er satt opp. API og workers må dele `NestSlate:DataPath` på serveren.

**Hvorfor:** «enkelt for hvermannsen»: ingen konfigurasjonsfiler å redigere for å komme i gang.

## 2026-12-09 – Automatisk oppdatering fra GitHub Releases (forslag, fase 2; avklart 2026-12-10)

**Foreslått:** en egen oppdateringstjeneste (Windows-tjeneste ved siden av IIS) som sjekker GitHub Releases, laster ned en pakket build med sjekksum og signatur, tar sikkerhetskopi av databasen, legger ut `app_offline.htm`, bytter filer, kjører migreringer, sjekker `/health` og ruller tilbake hvis noe feiler. Admin viser «ny versjon tilgjengelig» og har knappen. Skjermer laster seg selv på nytt via SignalR når API-versjonen endres, og portalen bruker Angular service worker for nye filer. Privat repo krever et token, kryptert som e-postpassordet.

**Hvorfor:** samme opplevelse som Velopack for en nettløsning: appen kan ikke bytte sine egne filer mens den kjører, så en liten separat prosess gjør byttet. Ikke besluttet før fase 2.

## 2026-12-09 – Første oppstart: SiteAdmin opprettes i nettleseren

**Bestemt:** så lenge ingen SiteAdmin med passnøkkel finnes, lar `/setup` første person opprette SiteAdmin med passnøkkel. Deretter er oppsettet stengt. `scripts/reset.ps1` (API-kommandoen `reset-setup`) sletter SiteAdmin-kontoene og åpner oppsettet igjen; familier og skjermer beholdes.

- **Fra samme maskin eller hjemmenettet** (loopback, 10/8, 172.16/12, 192.168/16, fc00::/7, fe80::/10) trengs ingen kode den første timen etter oppstart (`Setup:OpenWindowMinutes`, standard 60).
- **Ellers kreves oppsettkoden:** fra internett, etter tidsvinduet, eller når forespørselen kom via en proxy som ikke står i `ReverseProxy:KnownProxies` (en `X-Forwarded-For`/`Forwarded`-header som ikke er brukt). Koden skrives til `App_Data/setup-code.txt` (`Setup:CodeFile`) og loggen, og siden sier hvor filen ligger. Filen slettes når oppsettet er ferdig.
- `Setup:RequireCode = true` krever koden alltid, for installasjoner som står på internett fra start.
- **Restrisiko:** en reverse proxy på samme maskin som ikke sender `X-Forwarded-For` får alle forespørsler til å se lokale ut. Da beskytter bare tidsvinduet; dokumentert, og `RequireCode` anbefales bak proxy.

**Hvorfor:** den som installerer hjemme skal ikke lete i logger etter en kode, men en ny installasjon som er synlig på nett skal ikke kunne tas over av den første fremmede.

## 2026-12-09 – SiteAdmin bare med passnøkkel

**Bestemt:** SiteAdmin logger inn kun med passnøkkel, aldri med e-postkode. Økten varer maks 8 timer og overlever ikke at nettleseren lukkes. Admin-endepunktene krever rollen og `amr=passkey`. Siste passnøkkel kan ikke fjernes.

**Hvorfor:** SiteAdmin konfigurerer e-posten og kan ikke være avhengig av den; passnøkler er phishing-sikre.

## 2026-12-09 – E-post er valgfritt; varsler i appen

**Bestemt:** NestSlate kjører uten e-post. SiteAdmin kan sette opp en SMTP-server i Admin; passordet krypteres med ASP.NET Core Data Protection og vises aldri igjen. Uten e-post tilbys ikke e-postkoder, alle varsler er i appen, og siste passnøkkel kan ikke fjernes for noen.

**Hvorfor:** mange selvhostede installasjoner har ingen e-posttjeneste, og hemmeligheter skal aldri ligge i klartekst i databasen.

## 2026-12-09 – API på port 5180

**Bestemt:** API-et lytter på 5180 lokalt (5080 brukes av Brudvik.Api).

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

**Bestemt:** egen Identity 10 med passnøkler som hovedvei og e-postkode (6 siffer) når e-post er satt opp. Google, Apple og Microsoft kan komme senere. Ingen passord. Invitasjonen bekrefter e-posten.

**Hvorfor:** minst friksjon for familier, ingen kostnad per aktiv bruker, innloggingsside under eget merke og full kontroll over invitasjonsflyten. Entra External ID eller Auth0 kan kobles på senere som ekstern innlogging for bedriftskunder.

## 2026-12-09 – Søppeltømming starter med ICS

**Bestemt:** start med ICS og to–tre kommunale kilder. Flere kommuner legges til som egne `ISourceProvider`.

**Hvorfor:** det finnes ingen felles nasjonal API for tømmekalendere.

## 2026-12-09 – Egen dispatcher i stedet for MediatR

**Bestemt:** tynn egen dispatcher (`ICommand`, `IQuery<T>`, handlere registrert ved assembly-skanning).

**Hvorfor:** MediatR har kommersiell lisens fra versjon 13, og behovet er lite.
