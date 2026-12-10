import { ChangeDetectionStrategy, Component, DestroyRef, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslocoDirective } from '@jsverse/transloco';
import { errorKey } from '../../core/http/api-error';
import { Address, SourcesApi } from '../../core/sources/sources-api';

/**
 * Picks the home address for Min Renovasjon: the text is searched in Kartverket's address register (through the API)
 * after a short pause in typing, so nobody has to know their street code. Only the chosen address is passed on.
 */
@Component({
  selector: 'ns-waste-address',
  imports: [FormsModule, TranslocoDirective],
  template: `
    <div class="address" *transloco="let t">
      <label for="waste-address">{{ t('sources.address') }}</label>
      <input id="waste-address" type="search" autocomplete="off" [placeholder]="t('sources.addressSearch')"
        [ngModel]="query()" (ngModelChange)="type($event)" />
      @if (results().length) {
        <ul role="listbox" [attr.aria-label]="t('sources.addressResults')">
          @for (a of results(); track $index) {
            <li><button type="button" (click)="choose(a)"><strong>{{ a.text }}</strong><small>{{ a.postalPlace }}</small></button></li>
          }
        </ul>
      } @else if (searched() && query().trim().length >= 2) {
        <small class="muted">{{ t('sources.addressNone') }}</small>
      }
      @if (error(); as key) {
        <small class="problem" role="alert">{{ t(key) }}</small>
      }
    </div>
  `,
  styles: `
    .address { display: flex; flex-direction: column; gap: 6px; }
    ul { list-style: none; margin: 0; padding: 0; border: 1px solid var(--ns-line); border-radius: var(--ns-radius-small); }
    li + li { border-top: 1px solid var(--ns-line); }
    li button { width: 100%; display: flex; flex-direction: column; align-items: flex-start; padding: 8px 10px; border: 0;
      background: none; color: inherit; font: inherit; text-align: left; cursor: pointer; }
    li button:hover, li button:focus-visible { background: var(--ns-primary-soft); }
    small, .muted { color: var(--ns-muted); }
    .problem { color: var(--ns-danger); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WasteAddress {
  private readonly api = inject(SourcesApi);
  private timer: ReturnType<typeof setTimeout> | null = null;

  /** Emitted with the chosen address. */
  readonly chosen = output<Address>();

  /** The search text. */
  protected readonly query = signal('');

  /** The addresses found. */
  protected readonly results = signal<Address[]>([]);

  /** Whether a search has answered for the current text. */
  protected readonly searched = signal(false);

  /** Translation key of a failed search, or `null`. */
  protected readonly error = signal<string | null>(null);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.timer && clearTimeout(this.timer));
  }

  /**
   * Remembers the text and searches after a pause in typing.
   * @param text What was typed.
   */
  protected type(text: string): void {
    this.query.set(text);
    this.searched.set(false);
    if (this.timer) clearTimeout(this.timer);
    if (text.trim().length < 2) {
      this.results.set([]);
      return;
    }
    this.timer = setTimeout(() => void this.search(text.trim()), 350);
  }

  /**
   * Chooses an address and shows it in the field.
   * @param a The address.
   */
  protected choose(a: Address): void {
    this.chosen.emit(a);
    this.query.set(`${a.text}, ${a.postalPlace}`);
    this.results.set([]);
    this.searched.set(false);
  }

  private async search(text: string): Promise<void> {
    this.error.set(null);
    try {
      const found = await this.api.addresses(text);
      if (this.query().trim() !== text) return; // the person typed on; a newer search follows
      this.results.set(found);
      this.searched.set(true);
    } catch (e) {
      this.error.set(errorKey(e));
    }
  }
}
