import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { BoardLayoutView, BoardWidget, WidgetData } from 'widgets';

/** A board in the family's list. */
export interface DashboardSummary {
  /** The board. */
  id: string;
  /** Its name. */
  name: string;
  /** Number of widgets. */
  widgetCount: number;
  /** Number of displays showing it. */
  deviceCount: number;
  /** When it was last saved. */
  updatedAtUtc: string;
}

/** A board with its layout. */
export interface DashboardDetails {
  /** The board. */
  id: string;
  /** Its name. */
  name: string;
  /** Its widgets. */
  widgets: BoardWidget[];
  /** When it was last saved. */
  updatedAtUtc: string;
  /** Whether I may change it. */
  canEdit: boolean;
  /** Its other layouts for parts of the day. */
  layouts?: BoardLayoutView[];
}

/** Typed calls for NestSlate Studio's boards and for choosing a display's board. */
@Injectable({ providedIn: 'root' })
export class DashboardsApi {
  private readonly http = inject(HttpClient);

  /** @returns The family's boards. */
  list = (familyId: string): Promise<DashboardSummary[]> =>
    firstValueFrom(this.http.get<DashboardSummary[]>(`/api/families/${familyId}/dashboards`));

  /** @returns The new board's id. */
  create = (familyId: string, name: string): Promise<{ id: string }> =>
    firstValueFrom(this.http.post<{ id: string }>(`/api/families/${familyId}/dashboards`, { name }));

  /** @returns The board with its layout. */
  get = (familyId: string, id: string): Promise<DashboardDetails> =>
    firstValueFrom(this.http.get<DashboardDetails>(`/api/families/${familyId}/dashboards/${id}`));

  /** Saves name, the board's own layout and its other layouts. */
  save = (familyId: string, id: string, name: string, widgets: BoardWidget[], layouts: BoardLayoutView[] = []): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/dashboards/${id}`, { name, widgets, layouts }));

  /** The data the widgets of a layout would show on a screen, by widget id; the layout need not be saved. */
  preview = (familyId: string, widgets: BoardWidget[]): Promise<Record<string, WidgetData>> =>
    firstValueFrom(this.http.post<Record<string, WidgetData>>(`/api/families/${familyId}/dashboards/preview`, { widgets }));

  /** Deletes a board; its displays show no board until given another. */
  delete = (familyId: string, id: string): Promise<void> =>
    firstValueFrom(this.http.delete<void>(`/api/families/${familyId}/dashboards/${id}`));

  /** Chooses the board a display shows, or none. */
  choose = (familyId: string, deviceId: string, dashboardId: string | null): Promise<void> =>
    firstValueFrom(this.http.put<void>(`/api/families/${familyId}/devices/${deviceId}/dashboard`, { dashboardId }));
}
