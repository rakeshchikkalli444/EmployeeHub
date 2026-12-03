import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/** Rejects values that are only spaces (Validators.required lets "   " through). */
export const notBlank: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  typeof control.value === 'string' && control.value.length > 0 && control.value.trim().length === 0
    ? { blank: true }
    : null;

/** Hire date may be at most `days` in the future. Mirrors the server-side FluentValidation rule. */
export const maxFutureDays = (days: number): ValidatorFn => (control: AbstractControl): ValidationErrors | null => {
  if (!control.value) return null;
  const limit = new Date();
  limit.setHours(0, 0, 0, 0);
  limit.setDate(limit.getDate() + days);
  return new Date(control.value) > limit ? { maxFutureDays: { days } } : null;
};
