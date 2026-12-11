# Changelog

All notable changes to NestSlate are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0] - 2026-12-11

### Added
- Release script: `build/release.ps1 -Version x.y.z` checks main, runs the checks, packages and signs
  `NestSlate.{version}.{date}.zip` and publishes it as a GitHub release with the notes from this changelog.
- README with screenshots of Studio, Display and Admin from a demo family, and a page per app in `docs/` (`studio.md`,
  `display.md`, `admin.md`). NestSlate is released under the MIT License.
- Weekly menu: plan dinners a week at a time under Dinner in the portal, and the new weekly menu widget shows today's
  dinner and the coming days on the screens.
- Kitchen timer widget for touch screens: quick buttons chosen in Studio (such as 3, 5, 10 and 15 minutes), +1 minute,
  pause and stop. When the time is up the tile flashes and the screen beeps for a minute or until someone taps Done.
- Webhooks for messages: a family administrator makes a webhook under Messages and gets a secret address once.
  Homey flows, Home Assistant automations or any script post to it («The washing machine is done»), and the message
  shows on the screens at once under the webhook's name, for an hour unless told otherwise.
- News widget: a family administrator adds an RSS or Atom feed under Sources (a newspaper, the school, the club),
  and the widget shows the latest headlines, one at a time in focus with its first sentences and, on wide tiles, a
  QR code that opens the story on a phone.
- Smart home: a family administrator connects Homey Pro (local API key) or Home Assistant (long-lived token) under
  Smart home; the key is checked once, stored encrypted and never shown again. A new smart-home widget shows the
  chosen lights, plugs, sensors and locks with their state now, chosen in Studio from what the system offers.
- Homeys without local API keys (Homey Pro Early 2019) connect through an Athom account: the administrator makes an
  API client in Homey Developer Tools and signs in once; NestSlate then talks to the Homey on the home network and
  renews its session by itself.
- Screens may control the smart home: a family administrator ticks «May control the smart home» per screen, and only
  then do lights, plugs and switches in its smart-home widgets become buttons. Locks and alarms are never switched
  from a screen, and the server checks that the thing is on that screen's widgets.

- Photos: family members add photos under Photos in the portal, and a new photo widget shows them one at a time on the screens (10 seconds to 15 minutes each, in step across screens, cropped or whole). Pictures are scaled down and stripped of location data in the browser before upload; up to 200 per family. Screens in a shared space do not get photos from a widget marked private.
- Stars for tasks: finishing a task given to someone earns them a star, shown on the task widget as this week's count (from Monday). Stars stay when finished tasks are cleared, go away if the task is un-ticked, and can be hidden per widget in Studio.
- Privacy on shared screens: a widget can be marked private in Studio, and a screen can be marked as standing in a shared space (Screens). Such a screen never shows private widgets, on any board, layout or rotation, and never receives their data. Screens in a shared space are labelled in the list.
- Rotation between boards: a screen can take turns between its main board and up to four more, each shown for 15 seconds to an hour (chosen under Screens). The turn follows the clock, so screens side by side change together, and each board still picks its layout for the time of day. Small dots on the screen show where in the rotation it is. Deleting a board hands its screens over to the next board in their rotation.
- Weather warnings and air quality on the weather widget: MET's warnings for the place (yellow, orange, red) with their name and when they end, and air quality when it is or will be worse than low in the next twelve hours. Nothing is shown on an ordinary day; a one-row tile shows a small warning mark.
- Min Renovasjon: when the site administrator enters a key from Norkart in Admin → Sources, family administrators can add their home address as a waste source. The address is found in Kartverket's address register, so nobody needs a street code, and pickup dates show in the waste widget like an ICS calendar. The key is stored encrypted and never shown again; NestSlate ships no key of its own.
- Automatic updates from GitHub Releases, on Windows with IIS and on Linux with systemd. Admin → Overview shows the running and the latest release; the site administrator installs it with one button. A separate updater service checks the package's signature against NestSlate's release key, backs up the files and (with `mysqldump`) the database, takes NestSlate offline, replaces the files, and puts the previous version back if NestSlate does not answer afterwards. Database updates still run from Admin as before.
- Release packaging (`build/package.ps1`, `build/new-release-key.ps1`) and install scripts for Windows/IIS (`deploy/windows`) and Linux/systemd (`deploy/linux`). In a release the API also serves the portal at `/` and NestSlate Display at `/display/`, so one site runs everything.
- Layouts for parts of the day: a board can have up to three more layouts, each with a name and a time window (for example «Kveld» 17:00–22:00). A screen shows the layout whose window holds its own time, and the board's own layout otherwise. In Studio a new layout starts as a copy of the one on the canvas.
- The power widget can show what the family pays: the spot price, the price after strømstøtte, or Norgespris. The site administrator keeps the rates current in Admin → Sources; they start at the 2026 rates (77 øre threshold, 90 %, Norgespris 40 øre, all without VAT).
- Screens get a new device token every 30 days. The old token keeps working until the screen uses the new one, so a lost reply never locks a screen out, and is refused from then on.
- When someone pairs a screen, the family's other administrators get an e-mail (if e-mail is set up). Screens paired in the last week are marked «New» in the portal's screen list.
- Widget stacks: put up to four widgets on the same place in Studio, in priority order. The screen shows the ones that have something to show now (a shopping list with items, today's events, a pickup within the chosen days), taking turns every 15 seconds when several have, and falls back to a clock, weather or other always-filled widget when none has. In a stack, occasions and waste have an adjustable day limit.
- Solution structure: Domain, Application (CQRS with an in-house dispatcher), Infrastructure, Sources, Api and Workers,
  with an Angular workspace for the portal, the display and shared widgets.
- MySQL 8.4 with EF Core 10 (`MySql.EntityFrameworkCore`): UUIDv7 keys as `BINARY(16)`, UTC `DATETIME(6)`, a start-up
  guard that refuses other server versions, and local Docker with Mailpit.
- First-run setup in the browser: the first person creates the site administrator with a passkey. From the server's
  machine or local network no code is needed during the first hour; otherwise a one-time setup code is required, written
  to `App_Data/setup-code.txt` and the log. Untrusted proxies always require the code; `Setup:RequireCode` forces it.
  Setup closes once the site administrator exists; `scripts/reset.ps1` reopens it.
- Database step in first-run setup: enter the MySQL 8.4 server, database and account in the browser, test the
  connection and save. The password is stored encrypted in `App_Data/database.json`; an optional administrator account
  creates the database and tables once and is never stored. Offered only while no database is configured, so a
  database that is down never reopens it. `scripts/reset.ps1 -Database` forgets the settings.
- The API and workers start without a database; requests answer `503` with `database.not_configured` or
  `database.unavailable` instead of failing.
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

- Families: family administrators create families and become their first administrator. Members are listed with
  their role; administrators change roles and remove members, anyone can leave, and a family always keeps at least
  one administrator.
- Invitations by link and QR code (and e-mail when an e-mail server is configured): to a family as member or
  administrator, or, from NestSlate Admin, to become a family administrator. Links work once, expire after seven days,
  can be revoked, and only a hash of the token is stored. Accepting creates the account with a passkey, or joins with
  the signed-in account.
- NestSlate Admin › Family administrators: invite, list, revoke invitations and remove the role, without access to
  family content.
- Sign-in returns to the page that asked for it (for example an invitation).
- NestSlate Connect: an unconnected display shows a QR code and an eight-character code. A family member scans it
  (or types the code at `/connect`), checks that the code matches, chooses the family and names the screen. The
  display switches over at once.
- Screens on the family page: who connected each screen and when it was last seen. Administrators can disconnect any
  screen, members the ones they connected; the screen locks at once and shows a new code.
- NestSlate Display shows the family name and a large clock until NestSlate Studio gives it a board, keeps showing
  it when the server is briefly unreachable, and follows the family's language.
- NestSlate Studio: family administrators create boards and build them on a 12×8 grid at screen proportions. Widgets
  are added from a palette, dragged into place and resized from the corner, snapping to cells and never overlapping;
  position, size and options can also be set with the keyboard. Members see boards read-only.
- Clock widget (time, optional seconds and date, in the family's time zone and language).
- Weather widget with data from MET Norway (Yr): now, the next hours and the next days, depending on the tile's size.
  The place is picked by name from Kartverket's place-name register. Weather is off until the site administrator
  enters a contact for MET in Admin → Sources, as MET's terms require.
- Calendar widget (upcoming events by day, repeats expanded) and waste collection widget (next pickups, the first one
  large), both from ICS links a family administrator adds on the family page. Links are stored encrypted and never
  shown again; the page shows the host and whether the last fetch worked.
- Admin › Overview for the site administrator: version, runtime, database server and connection, whether the tables
  are up to date, and usage and health in numbers only (accounts, families, displays online, boards, failing
  sources, last fetch, e-mail and weather on or off). Nothing inside a family is shown.
- When a new version needs new tables, Admin › Overview lists the pending migrations and applies them, with a
  database administrator account that is used once and never stored. Before, they ran only in Development.
- NestSlate Display is an installable app (PWA): it opens full screen from the home screen, starts without network
  after the first visit, and updates itself to new versions within an hour. Tablets are kept awake while a board
  shows, and the board moves a few pixels every quarter of an hour against burn-in.
- Each screen can be renamed and given its own language and time zone on the family page (for example a screen at a
  cabin abroad); by default it follows the family. The screen switches at once.
- Power price widget: the spot price now (øre/kWh, with VAT except in NO4, or without), whether it is cheap or
  expensive compared with the rest of the day, a bar per coming hour including tomorrow once published, and the
  cheapest hour. Prices per area (NO1–NO5) from hvakosterstrommen.no.
- Transit widget: real-time departures from any stop in Norway via Entur, counting down in minutes, with late,
  cancelled and timetable-only departures marked in words. The stop is picked by name in Studio. Transit is off
  until the site administrator enters an Entur client name in Admin › Sources.
- The server fetches source data only for boards that a connected screen shows, shares one fetch between all boards
  using the same place or link, and keeps the last good data when a fetch fails. Links to the server itself or to
  link-local addresses are refused.
- Each screen can be given a board on the family page. Screens switch at once when given a board or when the board is
  saved, and draw it full screen.

- A calendar widget can combine up to five of the family's calendars, chosen per widget in Studio, so each screen can
  show its own set. Events are merged by time; each calendar has a fixed colour and a legend names them. Boards saved
  with one calendar keep working.

- Studio draws the widgets with real data, exactly as a screen will, also before the board is saved. Boards saved
  in the last day are fetched even before a screen shows them, so the preview fills in.

- Night mode per screen: between two times in the screen's time zone it can dim the board or show only a dim clock,
  set under Screens in the portal.

- The weather widget shows today's sunrise and sunset (MET Sunrise 3.0), or polar night and midnight sun. The times
  are fetched once a day per place; without them the weather shows as before.

- Messages: every family member can post short notes in the portal, and a new messages widget shows them on the
  screens, newest first, until the author or an administrator removes them. A message can be set to hold for a
  few hours, the rest of the day or until a chosen day and time; after that it shows as passed and is removed a day
  later.

- Occasions: administrators add birthdays (with the age if a birth year is given) and countdowns under Occasions in
  the portal, and a new occasions widget shows the next ones on the screens with the days left. A birthday
  today is celebrated with a soft glow and confetti (still for those who prefer reduced motion).

- Lists: administrators create shopping lists and task lists under Lists; every member adds items, gives tasks to a
  member and ticks them off in the portal. A shopping widget shows what is left to buy, and a task widget shows each
  member's progress and next task («Emma 3/5 › Vacuum»). Screens only show lists; they never change them.
- Studio shows a list picker for shopping and task widgets, and a short note for messages and occasions, instead of
  the waste source picker.

### Fixed

- The workers start again: they lacked the Identity store options (passkey table) and a display notifier, so the
  database model and the startup check failed.
- Times from the database (expiry, last seen, saved) were shown an hour wrong in the browser: they are now marked as
  UTC.
- The API now sends enums as names (`"Admin"`, `"Member"`). Before, roles arrived as numbers, so family pages never
  showed administrator actions and inviting with a role failed.

### Security

- .NET packages updated to 10.0.16, which fixes a moderate vulnerability in ASP.NET Core Identity (GHSA-47j5-f64q-w7xc).

### Changed
- Release files are named `NestSlate.{version}.{date}.zip` (with `.sig`) and `NestSlate.Updater.{version}.{date}.zip`;
  the updater and the install scripts look for these names.

- Dates and numbers in the portal and on the screens follow the chosen language: Norwegian `10.12.2026, 16:36`, true
  minus signs and spaced thousands, instead of US formats.
- The screen looks more finished: softly lit tiles with a glow and marker in each widget's colour, small uppercase
  headings without provider names (the credit line names Yr and Entur), a faint glow behind the board, day headings
  with a rule and an icon when the calendar is empty, row lines between departures and a clearer current hour for
  power. Credit lines now always sit inside their tile.
- Widgets can be smaller: clock, weather, power and waste down to 2×1 cells, calendar and departures 3×2. A one-row
  tile shows a compact line without heading. New widgets start at a size with room for their full view.
- Compact tiles line up: the small clock shows the time with weekday over date from the left, the small waste tile a
  bin icon with the pickup and day centred; dates read «Fredag 25. des.» instead of capitalising every word.
- Weather days: weekday, symbol, lowest and highest temperature each stand in their own column, the numbers
  right-aligned, so the forecast reads straight down.
- Departures: all line badges are the same width and the destinations and times line up in columns.
- Drop-down lists draw their own chevron in the theme's colours, with room from the edge, instead of the browser's
  arrow.

- The portal is now a working tool rather than a set of pages:
  - A side menu holds the family's sections (Boards, Screens, Sources, Members), a family switcher, Admin for the site
    administrator, and the account, language and sign-out at the bottom.
  - Every view fills the window with a header and panels, and the window never scrolls; long lists scroll inside their
    own panel.
  - Boards appear as cards with a miniature of each layout.
  - Screens, sources, members and family administrators are each a list with details or a form beside it.
  - Admin › Overview leads with the key numbers.
  - The portal opens the family last worked in.
- Studio fills the whole window: a toolbar, the widget palette, the canvas scaled to fit (16:9, no scrolling) and the
  inspector. Widgets can be dragged from the palette onto the board, with a marker showing where they will land and
  whether they fit; clicking a palette tile still places it in the first free spot.
- Data Protection keys default to `{DataPath}/keys`, protected with machine-wide DPAPI on Windows, so the API and the
  workers can share them.
