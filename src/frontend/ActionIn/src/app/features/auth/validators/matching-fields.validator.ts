import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

export function matchingFieldsValidator(field: string, confirmationField: string): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const value: unknown = group.get(field)?.value;
    const confirmation: unknown = group.get(confirmationField)?.value;

    if (!confirmation) {
      return null;
    }

    return value === confirmation ? null : { fieldsMismatch: { field, confirmationField } };
  };
}
