import { FormControl } from '@angular/forms';
import { usernameValidator } from './username.validator';

describe('usernameValidator', () => {
  const validate = (value: string) => usernameValidator(new FormControl(value));

  it('accept letters, digits, dots, underscores and hyphens', () => {
    expect(validate('john-doe_1-a')).toBeNull();
  });

  it('accept the minimum and maximum length', () => {
    expect(validate('a'.repeat(4))).toBeNull();
    expect(validate('a'.repeat(30))).toBeNull();
  });

  it('leaves an empty value to Validators.required', () => {
    expect(validate('')).toBeNull();
  });

  it('rejects a username shorten than the minimum', () => {
    expect(validate('abc')).toEqual({ usernameTooShort: { requiredLength: 4, actualLength: 3 } });
  });

  it('rejects a username longer than the maximum', () => {
    expect(validate('c'.repeat(31))).toEqual({
      usernameTooLong: { requiredLength: 30, actualLength: 31 },
    });
  });

  it.each(['john doe', 'joão', 'john@doe', 'john!'])('rejects "%s"', (value) => {
    expect(validate(value)).toEqual({ usernameInvalidCharacter: true });
  });
});
