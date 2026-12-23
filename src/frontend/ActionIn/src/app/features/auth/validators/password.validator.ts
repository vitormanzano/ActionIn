import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { AccountRules } from './account-rules';

const { minLength, maxLength } = AccountRules.password;

export const passwordValidator: ValidatorFn = (
  control: AbstractControl,
): ValidationErrors | null => {
  const value: unknown = control.value;

  if (typeof value !== 'string' || value === '') {
    return null;
  }

  if (value.length < minLength) {
    return { passwordTooShort: { requiredLength: minLength, actualLength: value.length } };
  }

  if (value.length > maxLength) {
    return { passwordTooLong: { requiredLength: maxLength, actualLength: value.length } };
  }

  return null;
};
