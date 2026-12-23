import { FormControl } from '@angular/forms';
import { passwordValidator } from './password.validator';

describe('passwordValidator', () => {
  const validate = (value: string) => passwordValidator(new FormControl(value));

  it('accept the minimum and maximum length', () => {
    expect(validate('a'.repeat(4))).toBeNull();
    expect(validate('a'.repeat(128))).toBeNull();
  });

  it('leaves an empty value to Validators.required', () => {
    expect(validate('')).toBeNull();
  });

  it('rejects a password shorten than the minimum', () => {
    expect(validate('abc')).toEqual({ passwordTooShort: { requiredLength: 4, actualLength: 3 } });
  });

  it('rejects a password longer than the minimum', () => {
    expect(validate('c'.repeat(129))).toEqual({
      passwordTooLong: { requiredLength: 128, actualLength: 129 },
    });
  });
});
