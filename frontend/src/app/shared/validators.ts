import { ValidatorFn } from '@angular/forms';

// Like Validators.required, but also rejects text made only of spaces.
export const notBlank: ValidatorFn = control =>
  typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;