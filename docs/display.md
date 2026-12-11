# NestSlate Display

NestSlate Display is a light progressive web app for the screens on the wall: an old tablet, a TV with a browser, a
mini PC behind a monitor. It shows one family's board, updates live and keeps running without a person nearby.
Locally it runs at `http://localhost:4300`; in a release it is served from `/display/` on the same site as the portal.

[← Back to the README](../README.md) · [Studio](studio.md) · [Admin](admin.md)

## Pairing with NestSlate Connect

<img src="screenshots/en/display-connect.png" alt="The pairing screen with a QR code and an eight-character code" width="720">

A new screen shows a QR code and a code that changes every five minutes. Scan it with a phone where you are signed in
(or open `/connect` and type the code), check that the codes match, choose the family and give the screen a name.
The screen gets its own token, which is rotated every 30 days; the server stores only a hash. Other family
administrators are told when a new screen is connected, and new screens are marked «New» for a week.

## On the wall

<img src="screenshots/en/display-kitchen.png" alt="The kitchen board: clock, weather, power price, calendar, departures, weekly menu, tasks, shopping list and occasions" width="900">

<img src="screenshots/en/display-hall.png" alt="The hall board: clock, messages, weather, departures, news, kitchen timer and power price" width="900">

- **Live.** Changes in Studio, new messages and ticked-off items reach the screen at once over SignalR.
- **Own language and time zone.** Each screen can have its own name, language (Norwegian or English) and time zone.
- **Rotation.** A screen can rotate between its main board and up to four more. The turn is counted from the clock, so
  screens side by side switch together.
- **Layouts for the time of day** switch by themselves, also without network.
- **Night mode** per screen: as by day, dim the board, or only a dimmed clock, between two times.
- **Shared rooms.** A screen marked as standing in a shared room never receives private widgets.
- **Smart-home control** only on screens where a family administrator allows it; locks and alarms are never switched
  from a screen.
- **Unattended.** The app caches itself to start without network, keeps the screen awake with Screen Wake Lock,
  updates itself when a new version is out, and moves the board a few pixels now and then against burn-in.

## Revoking

Disconnect a screen in Studio and it locks at once and shows a new pairing code; its token no longer works.
