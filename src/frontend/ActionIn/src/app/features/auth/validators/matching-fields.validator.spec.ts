import { FormControl, FormGroup } from '@angular/forms';
import { matchingFieldsValidator } from './matching-fields.validator';

describe('matchingFieldsValidator', () => {
  const validator = matchingFieldsValidator('password', 'confirmation');
  const validate = (password: string, confirmation: string) =>
    validator(
      new FormGroup({
        password: new FormControl(password),
        confirmation: new FormControl(confirmation),
      }),
    );

  it('accept equal values', () => {
    expect(validate('secret', 'secret')).toBeNull();
  });

  it('rejects different values', () => {
    expect(validate('secret', 'other')).toEqual({
      fieldsMismatch: { field: 'password', confirmationField: 'confirmation' },
    });
  });

  it('leaves an empty confirmation to Validation.required', () => {
    expect(validate('secret', '')).toBeNull();
  });
});
