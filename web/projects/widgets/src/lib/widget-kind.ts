/**
 * The kinds of widget and their fixed brand colour. A widget's colour means the same everywhere (Studio, Display,
 * e-mail): weather is yellow, calendar blue, waste collection green, messages orange, occasions the accent colour, lists and tasks purple.
 */
export type WidgetKind = 'clock' | 'weather' | 'calendar' | 'waste' | 'power' | 'transit' | 'messages' | 'occasions' | 'shopping' | 'tasks' | 'photos' | 'smartHome' | 'news' | 'timer' | 'menu';

/** The palette custom property (from assets/colors/palette.json) each widget kind uses as its accent. */
export const WIDGET_ACCENT: Readonly<Record<WidgetKind, string>> = {
  clock: 'var(--ns-navy)',
  weather: 'var(--ns-weather)',
  calendar: 'var(--ns-calendar)',
  waste: 'var(--ns-waste)',
  power: 'var(--ns-coral)',
  transit: 'var(--ns-indigo)',
  messages: 'var(--ns-orange)',
  occasions: 'var(--ns-dark-accent)',
  shopping: 'var(--ns-agenda)',
  tasks: 'var(--ns-agenda)',
  photos: 'var(--ns-calendar)',
  smartHome: 'var(--ns-slate-purple)',
  news: 'var(--ns-indigo)',
  timer: 'var(--ns-coral)',
  menu: 'var(--ns-orange)',
};

/**
 * The colours of the calendars a calendar widget combines, by their order in the widget (first chosen, first colour).
 * Fixed and never repeated, so a calendar keeps its colour and five stay apart also for colour-blind readers (checked
 * against the night tile); the calendar widget therefore combines at most five. Names are shown beside the colours.
 */
export const CALENDAR_COLORS: readonly string[] = [
  'var(--ns-calendar)',
  'var(--ns-weather)',
  'var(--ns-waste)',
  'var(--ns-dark-accent)',
  'var(--ns-coral)',
];
