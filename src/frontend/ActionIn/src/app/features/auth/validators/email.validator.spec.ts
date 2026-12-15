import { FormControl } from '@angular/forms';
import { emailValidator } from './email.validator';

describe('emailValidator', () => {
  const validate = (value: string) => emailValidator(new FormControl(value));

  it('accept the maximum length', () => {
    expect(validate('a'.repeat(254))).toBeNull();
  });

  it('leaves an empty value to Validators.required', () => {
    expect(validate('')).toBeNull();
  });

  it('rejects a email longer than the maximum', () => {
    expect(validate('c'.repeat(255))).toEqual({
      emailTooLong: { requiredLength: 254, actualLength: 255 },
    });
  });
});
