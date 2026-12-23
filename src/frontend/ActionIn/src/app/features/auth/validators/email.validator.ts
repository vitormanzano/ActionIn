import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { AccountRules } from './account-rules';

const { maxLength } = AccountRules.email;

export const emailValidator: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value: unknown = control.value;

  if (typeof value !== 'string' || value === '') {
    return null;
  }

  if (value.length > maxLength) {
    return { emailTooLong: { requiredLength: maxLength, actualLength: value.length } };
  }

  return null;
};
