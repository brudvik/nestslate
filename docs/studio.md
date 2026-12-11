# NestSlate Studio

NestSlate Studio is the part of the portal where a family builds its boards and keeps the things the screens show:
lists, the dinner plan, birthdays, messages, photos, sources and members. It runs at the portal's address
(`http://localhost:4200` locally) and works on a phone, a tablet or a computer.

[← Back to the README](../README.md) · [Display](display.md) · [Admin](admin.md)

## Boards

<img src="screenshots/en/studio-boards.png" alt="The family's boards in Studio, each with a miniature of its layout" width="720">

A family can have as many boards as it likes: one for the kitchen, one for the hall, one for the cabin. Each card shows
a miniature of the layout, how many widgets and screens it has and when it was last saved.

## The editor

<img src="screenshots/en/studio-editor.png" alt="The Studio editor with the weather widget selected and its settings in the inspector" width="720">

- **Grid of 12 columns.** Drag a widget from the list on the left, then move and resize it. The board is drawn with real
  data while you build, so what you see is what the screen will show.
- **The inspector** on the right holds the selected widget's settings: the place for the weather, the stop for
  departures, the list for tasks, the calendars to combine, and so on.
- **Layouts for parts of the day.** A board has its own layout («All day») and up to three more, each for a time span –
  for example dinner and tomorrow's calendar in the evening instead of departures. The screen switches by itself.
- **Stacks.** Widgets placed on exactly the same cells form a stack of up to four cards, in priority order. A card that
  may be empty (shopping list, tasks, messages, calendar, occasions, waste collection) shows when it has something to
  show; otherwise the next card takes the place. A place is never empty.
- **Private widgets.** Mark a widget private and screens that stand in a shared room never show it – filtered on the
  server, so nothing private reaches the screen.

### Widgets

| Widget | What it shows |
|---|---|
| Clock | Time and date in the screen's own language and time zone |
| Weather | Now, the next hours and days from MET (Yr), with sunrise, sunset, warnings and air quality |
| Calendar | Up to five ICS calendars combined, each in its own colour |
| Waste collection | The next collections, from an ICS link or Min Renovasjon |
| Power price | Today's prices by hour for a price area, with power support or Norgespris if the family has it |
| Departures | Real-time departures from a stop, from Entur |
| Messages | Short notes to the screens, from the portal or from a webhook (Homey, Home Assistant, scripts) |
| Occasions | Birthdays with age, and countdowns |
| Shopping list | What is left to buy |
| Tasks | Tasks per person with progress and stars |
| Photos | The family's photos as a slideshow |
| Smart home | Lights, plugs, sensors and locks from Homey or Home Assistant |
| News | Headlines from an RSS or Atom feed, with a QR code to read on the phone |
| Kitchen timer | Quick timers for touch screens, with sound when the time is up |
| Weekly menu | Today's dinner and the coming days |

## Screens

<img src="screenshots/en/studio-screens.png" alt="Screens in Studio: the kitchen screen with its board, shared-room setting, smart-home control and rotation" width="720">

Every paired screen is listed with who connected it and when it was last seen. Per screen you choose the board, whether
it stands in a shared room, whether it may control the smart home, which boards it rotates between, its name,
language, time zone and night mode. **Disconnect** locks the screen at once and it shows a new pairing code.

## Lists, dinner and occasions

<img src="screenshots/en/studio-lists.png" alt="The task list with items assigned to family members, some done" width="720">

Shopping lists and task lists are shared by everyone in the family. Tasks can be assigned to a person; finishing them
earns stars on the screens.

<img src="screenshots/en/studio-meals.png" alt="The dinner plan for week 50" width="720">

The dinner plan is written a week at a time and saved as you leave each field.

<img src="screenshots/en/studio-occasions.png" alt="Birthdays and countdowns" width="720">

Birthdays show the age they will turn; countdowns count down to trips and holidays.

## Sources and members

<img src="screenshots/en/studio-sources.png" alt="Family sources: a holiday calendar and a news feed" width="720">

Calendars (ICS), waste collection and news feeds are added under **Sources**. Links are stored encrypted and never
shown again.

<img src="screenshots/en/studio-members.png" alt="Family members with their roles" width="720">

Family administrators invite members with a link or QR code (and by e-mail when the server has e-mail). Members sign in
with passkeys.
