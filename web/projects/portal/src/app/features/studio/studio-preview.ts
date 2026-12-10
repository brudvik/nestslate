import { DestroyRef, Signal, effect, inject, signal } from '@angular/core';
import { BoardWidget, WidgetData } from 'widgets';
import { DashboardsApi } from '../../core/dashboards/dashboards-api';

/** How long the layout must stand still before asking for its data, so dragging does not send a request per cell. */
const SETTLE_MS = 400;

/** How often the data is read again while Studio is open, to pick up fresh fetches (departures, new sources). */
const REFRESH_MS = 60_000;

/**
 * Keeps Studio's canvas filled with the data each widget would show on a screen. It asks the server for the layout as
 * it stands, saved or not, shortly after each change and once a minute. Data that has never been fetched shows as
 * waiting; the workers fetch for boards saved in the last day, so it fills in soon after saving. A failed read keeps
 * the last data: the preview is a help, not a source of errors.
 * Call in an injection context.
 * @param familyId The family.
 * @param widgets The layout.
 * @returns The data by widget id.
 */
export function studioPreview(familyId: Signal<string>, widgets: Signal<readonly BoardWidget[]>): Signal<Readonly<Record<string, WidgetData>>> {
  const api = inject(DashboardsApi);
  const data = signal<Readonly<Record<string, WidgetData>>>({});
  let timer: ReturnType<typeof setTimeout> | undefined;
  const read = async () => {
    const layout = [...widgets()];
    if (!layout.length) return data.set({});
    try {
      data.set(await api.preview(familyId(), layout));
    } catch {
      // keep what is shown
    }
  };
  effect(() => {
    widgets();
    familyId();
    clearTimeout(timer);
    timer = setTimeout(read, SETTLE_MS);
  });
  const refresh = setInterval(read, REFRESH_MS);
  inject(DestroyRef).onDestroy(() => {
    clearTimeout(timer);
    clearInterval(refresh);
  });
  return data.asReadonly();
}
