import { ChangeDetectionStrategy, Component, InjectionToken, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

/** One thing in the smart home, as the server sends it. */
export interface SmartEntity {
  /** The reference stored in the widget, such as `homey:…:onoff` or `ha:light.kitchen`. */
  ref: string;
  /** The name. */
  name: string;
  /** The room, if known. */
  zone: string | null;
  /** `switch`, `light`, `sensor`, `binary`, `lock` or `other`. */
  kind: string;
  /** `on`/`off`, `locked`/`unlocked`, a number written with a dot, or `null` when unknown. */
  state: string | null;
  /** The unit of a number. */
  unit: string | null;
  /** Whether a screen allowed to may switch it. */
  switchable: boolean;
}

/** A smart-home widget's data. */
export interface SmartHomeData {
  /** The chosen entities, in the order chosen. */
  entities: SmartEntity[];
}

/**
 * Switches things from a screen. Only the display provides it, and only says yes when a family administrator has let
 * that screen control the smart home; the server checks again either way. Studio has none, so its canvas only shows.
 */
export interface SmartHomeSwitch {
  /**
   * Whether this screen may switch at all.
   * @returns Whether it may.
   */
  allowed(): boolean;
  /**
   * Switches an entity.
   * @param ref The entity.
   * @param on On or off.
   * @returns Whether the server accepted it.
   */
  switch(ref: string, on: boolean): Promise<boolean>;
}

/** Where the smart-home widget gets its switch; missing means read only. */
export const SMART_HOME_SWITCH = new InjectionToken<SmartHomeSwitch>('SMART_HOME_SWITCH');

/**
 * The smart-home widget: the lights, plugs, sensors and locks chosen in Studio, with their state now. On a screen a
 * family administrator has allowed, lights and plugs are buttons that switch them; locks and alarms never are. A
 * switch shows its new state at once and goes back if the system refuses.
 */
@Component({
  selector: 'nsw-smart-home-widget',
  imports: [TranslocoPipe],
  template: `
    <ul [class.compact]="height() === 1">
      @for (e of entities(); track e.ref) {
        <li [class]="e.kind" [class.on]="e.state === 'on' || e.state === 'unlocked'">
          @if (canSwitch(e)) {
            <button type="button" class="toggle" [disabled]="busy().has(e.ref)" [attr.aria-pressed]="e.state === 'on'"
              (click)="toggle(e)">
              <span class="name">{{ e.name }}</span>
              <span class="state">{{ label(e) | transloco }}</span>
            </button>
          } @else {
            <span class="name">{{ e.name }}</span>
            @if (isNumber(e)) {
              <span class="state number">{{ e.state }}@if (e.unit) {<small>{{ e.unit }}</small>}</span>
            } @else {
              <span class="state">{{ label(e) | transloco }}</span>
            }
          }
        </li>
      }
    </ul>
  `,
  styles: `
    :host { display: block; height: 100%; overflow: hidden; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fill, minmax(9em, 1fr)); gap: 0.45em; }
    ul.compact { display: flex; flex-wrap: wrap; gap: 0.3em 0.9em; }
    li { display: flex; align-items: baseline; justify-content: space-between; gap: 0.6em; min-width: 0;
      padding: 0.35em 0.6em; border-radius: 0.6em; background: color-mix(in srgb, var(--ns-dark-text) 7%, transparent); }
    li.on { background: color-mix(in srgb, var(--ns-weather) 22%, transparent); }
    li.lock.on { background: color-mix(in srgb, var(--ns-coral) 22%, transparent); }
    .name { min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .state { font-weight: 800; white-space: nowrap; font-variant-numeric: tabular-nums; }
    .state small { font-weight: 600; margin-left: 0.15em; opacity: 0.75; }
    .toggle { all: unset; box-sizing: border-box; display: flex; align-items: baseline; justify-content: space-between; gap: 0.6em;
      width: 100%; min-width: 0; min-height: 2.2em; cursor: pointer; }
    .toggle:disabled { opacity: 0.6; cursor: progress; }
    .toggle:focus-visible { outline: 2px solid var(--ns-slate-purple); outline-offset: 0.3em; border-radius: 0.3em; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SmartHomeWidget {
  /** The data. */
  readonly data = input.required<SmartHomeData>();

  /** The tile's height in rows; one row lays the entities out in a line. */
  readonly height = input(2);

  private readonly switcher = inject(SMART_HOME_SWITCH, { optional: true });

  /** States changed here, by ref, until the next board brings what the system says. */
  private readonly local = linkedSignal<SmartHomeData, Map<string, string>>({ source: this.data, computation: () => new Map() });

  /** Switches waiting for an answer. */
  protected readonly busy = signal(new Set<string>());

  /** The entities with any switch made here applied. */
  protected readonly entities = computed(() => {
    const local = this.local();
    return this.data().entities.map((e) => (local.has(e.ref) ? { ...e, state: local.get(e.ref)! } : e));
  });

  /**
   * Whether an entity is a button here.
   * @param e The entity.
   * @returns Whether it is.
   */
  protected canSwitch(e: SmartEntity): boolean {
    return e.switchable && !!this.switcher?.allowed();
  }

  /**
   * Whether an entity shows a number.
   * @param e The entity.
   * @returns Whether it does.
   */
  protected isNumber(e: SmartEntity): boolean {
    return e.kind === 'sensor' && e.state !== null;
  }

  /**
   * The translation key for an entity's state.
   * @param e The entity.
   * @returns The key.
   */
  protected label(e: SmartEntity): string {
    if (e.state === null) return 'widgets.smart.unknown';
    if (e.kind === 'binary') return e.state === 'on' ? 'widgets.smart.detected' : 'widgets.smart.clear';
    return `widgets.smart.${e.state === 'on' || e.state === 'off' || e.state === 'locked' || e.state === 'unlocked' ? e.state : 'unknown'}`;
  }

  /**
   * Switches an entity, showing the new state at once and going back if refused.
   * @param e The entity.
   */
  protected async toggle(e: SmartEntity): Promise<void> {
    if (!this.switcher) return;
    const on = e.state !== 'on';
    this.busy.update((s) => new Set(s).add(e.ref));
    const before = this.local().get(e.ref);
    this.local.update((m) => new Map(m).set(e.ref, on ? 'on' : 'off'));
    const ok = await this.switcher.switch(e.ref, on).catch(() => false);
    if (!ok) this.local.update((m) => { const next = new Map(m); if (before === undefined) next.delete(e.ref); else next.set(e.ref, before); return next; });
    this.busy.update((s) => { const next = new Set(s); next.delete(e.ref); return next; });
  }
}
