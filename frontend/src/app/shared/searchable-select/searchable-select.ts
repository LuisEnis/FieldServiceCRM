import {AfterViewInit, ChangeDetectorRef, Component, DestroyRef, effect, inject, input, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ControlValueAccessor, FormControl, NgControl, ReactiveFormsModule } from '@angular/forms';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { ErrorStateMatcher } from '@angular/material/core';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Observable, Subject, catchError, debounce, of, switchMap, tap, timer } from 'rxjs';

export type SelectValue = string | number;

export interface SelectOption {
  value: SelectValue;
  label: string;
  hint?: string;   // small grey text next to the label, for example a customer's city
}

// A dropdown with a search box. Use it like any form field:
//   <app-searchable-select label="Priority" [options]="priorityOptions" formControlName="priority" />
//   <app-searchable-select label="Customer" [searchFn]="searchCustomers" formControlName="customerId" />
@Component({
  selector: 'app-searchable-select',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatAutocompleteModule,
    MatIconModule,
    MatButtonModule,
    MatProgressSpinnerModule
  ],
  templateUrl: './searchable-select.html',
  styleUrl: './searchable-select.scss'
})
export class SearchableSelect implements ControlValueAccessor, AfterViewInit {
  // The form control this component is plugged into (null if it's used without a form).
  private readonly ngControl = inject(NgControl, { self: true, optional: true });

  private readonly changeDetector = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly label = input.required<string>();

  // Local mode: a fixed list, filtered in the browser.
  readonly options = input<SelectOption[] | null>(null);

  // Server mode: asks the API for matches. When set, it takes over from "options".
  readonly searchFn = input<((term: string) => Observable<SelectOption[]>) | null>(null);

  // The text to show for the current value until the real option has been loaded (edit forms).
  readonly initialLabel = input<string | null>(null);

  readonly placeholder = input('');
  readonly clearable = input(true);
  readonly errorText = input('This field is required');

  // What is in the text box: text while typing, or the chosen option after picking one.
  protected readonly text = new FormControl<string | SelectOption>('', { nonNullable: true });
  protected readonly visible = signal<SelectOption[]>([]);
  protected readonly loading = signal(false);
  protected readonly disabled = signal(false);

  // Tells Material when to paint the field red: when the outer form control is invalid and touched.
  protected readonly matcher: ErrorStateMatcher = {
    isErrorState: () => {
      const control = this.ngControl?.control;
      return !!control && control.invalid && control.touched;
    }
  };

  private value: SelectValue | null = null;
  private selected: SelectOption | null = null;
  private readonly query$ = new Subject<{ term: string; immediate: boolean }>();

  private onChange: (value: SelectValue | null) => void = () => {};
  private onTouched: () => void = () => {};

  constructor() {
    if (this.ngControl) {
      this.ngControl.valueAccessor = this;
    }

    this.query$
      .pipe(
        // Typing waits for a short pause before calling the server. Opening the list is immediate.
        debounce(query => timer(query.immediate || !this.searchFn() ? 0 : 250)),
        tap(() => {
          if (this.searchFn()) {
            this.loading.set(true);
          }
        }),
        // A new search cancels the one still running, so an old slow answer can't replace a newer one.
        switchMap(query => this.fetch(query.term)),
        takeUntilDestroyed()
      )
      .subscribe(options => {
        this.visible.set(options);
        this.loading.set(false);
      });

    this.text.valueChanges.pipe(takeUntilDestroyed()).subscribe(value => {
      // A string means the user is typing. An object means an option was just picked.
      if (typeof value === 'string') {
        this.query$.next({ term: value, immediate: false });
      }
    });

    // If the options or the initial label arrive after the form set a value, show the right text.
    effect(() => {
      this.options();
      this.initialLabel();
      untracked(() => {
        if (this.value !== null) {
          this.applySelected(this.resolve(this.value));
        }
      });
    });
  }
    // Marking the whole form as touched (when Save is pressed) changes the outer control without telling
  // this component. Listening to the control's events lets the dropdown redraw its red state at once.
  ngAfterViewInit(): void {
    this.ngControl?.control?.events
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.changeDetector.markForCheck());
  }

  // ----- ControlValueAccessor: how the form talks to this component -----

  writeValue(value: SelectValue | null): void {
    this.value = value ?? null;
    this.applySelected(this.value === null ? null : this.resolve(this.value));
  }

  registerOnChange(fn: (value: SelectValue | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled.set(isDisabled);
    if (isDisabled) {
      this.text.disable({ emitEvent: false });
    } else {
      this.text.enable({ emitEvent: false });
    }
  }

  // ----- Events from the template -----

  protected touch(): void {
    this.onTouched();
  }

  protected onFocus(event: FocusEvent): void {
    (event.target as HTMLInputElement).select();   // so typing replaces the shown text
    this.query$.next({ term: '', immediate: true });
  }

  protected onSelected(option: SelectOption): void {
    this.selected = option;
    this.value = option.value;
    this.onChange(option.value);
  }

  protected onPanelClosed(): void {
    const current = this.text.value;

    // The user emptied the box and left it: that means "no value".
    if (typeof current === 'string' && current.trim() === '' && this.clearable()) {
      this.clear();
      return;
    }

    // Free text is not a value: show the chosen option again.
    this.text.setValue(this.selected ?? '', { emitEvent: false });
    this.onTouched();
  }

  protected clear(): void {
    const hadValue = this.value !== null;

    this.value = null;
    this.selected = null;
    this.text.setValue('', { emitEvent: false });

    if (hadValue) {
      this.onChange(null);
    }
    this.onTouched();
  }

  protected readonly display = (option: SelectOption | string | null): string =>
    typeof option === 'string' ? option : (option?.label ?? '');

  protected hasText(): boolean {
    const current = this.text.value;
    return typeof current === 'string' ? current.length > 0 : true;
  }

  // ----- Helpers -----

  private fetch(term: string): Observable<SelectOption[]> {
    const search = this.searchFn();
    if (search) {
      return search(term).pipe(catchError(() => of([] as SelectOption[])));
    }

    const needle = term.trim().toLowerCase();
    const all = this.options() ?? [];

    return of(
      needle
        ? all.filter(
            option =>
              option.label.toLowerCase().includes(needle) ||
              (option.hint ?? '').toLowerCase().includes(needle)
          )
        : all
    );
  }

  // Finds the option for a value: in the local list, or from what we already know, or from the initial label.
  private resolve(value: SelectValue): SelectOption {
    const fromOptions = this.options()?.find(option => option.value === value);
    if (fromOptions) {
      return fromOptions;
    }

    if (this.selected && this.selected.value === value && this.selected.label !== String(value)) {
      return this.selected;
    }

    return { value, label: this.initialLabel() ?? String(value) };
  }

  private applySelected(option: SelectOption | null): void {
    this.selected = option;
    this.text.setValue(option ?? '', { emitEvent: false });
  }
}