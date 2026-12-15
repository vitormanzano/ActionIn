import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { AccountRules } from './account-rules';

const { minLength, maxLength, allowedCharacters } = AccountRules.username;

export const usernameValidator: ValidatorFn = (
  control: AbstractControl,
): ValidationErrors | null => {
  const value: unknown = control.value;

  if (typeof value !== 'string' || value === '') {
    return null;
  }

  if (value.length < minLength) {
    return { usernameTooShort: { requiredLength: minLength, actualLength: value.length } };
  }

  if (value.length > maxLength) {
    return { usernameTooLong: { requiredLength: maxLength, actualLength: value.length } };
  }

  if (!allowedCharacters.test(value)) {
    return { usernameInvalidCharacter: true };
  }

  return null;
};
