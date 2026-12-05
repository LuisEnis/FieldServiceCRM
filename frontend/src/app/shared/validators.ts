import { ValidatorFn } from '@angular/forms';

// Like Validators.required, but also rejects text made only of spaces.
export const notBlank: ValidatorFn = control =>
  typeof control.value === 'string' && control.value.trim().length === 0 ? { required: true } : null;

// Matches the server's password rules: an uppercase letter, a lowercase letter, a digit and a symbol.
// The minimum length is checked separately with Validators.minLength(8).
export const strongPassword: ValidatorFn = control => {
  const value = typeof control.value === 'string' ? control.value : '';

  if (value.length === 0) {
    return null;   // an empty field is the "required" rule's job
  }

  const strong =
    /[a-z]/.test(value) && /[A-Z]/.test(value) && /\d/.test(value) && /[^A-Za-z0-9]/.test(value);

  return strong ? null : { weakPassword: true };
};

// The field must have the same value as another field in the same form (for "confirm password").
export function matchesControl(otherName: string): ValidatorFn {
  return control => {
    const other = control.parent?.get(otherName);
    return other && control.value !== other.value ? { mismatch: true } : null;
  };
}

// The field must NOT have the same value as another field in the same form (new password vs current).
export function differsFromControl(otherName: string): ValidatorFn {
  return control => {
    const other = control.parent?.get(otherName);
    return other && control.value && control.value === other.value ? { sameAsOther: true } : null;
  };
}