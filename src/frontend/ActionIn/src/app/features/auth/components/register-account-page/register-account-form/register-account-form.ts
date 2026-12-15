import { ChangeDetectionStrategy, Component } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { usernameValidator } from '../../../validators/username.validator';
import { emailValidator } from '../../../validators/email.validator';
import { passwordValidator } from '../../../validators/password.validator';
import { matchingFieldsValidator } from '../../../validators/matching-fields.validator';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-register-account-form',
  styleUrl: './register-account-form.css',
  templateUrl: './register-account-form.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegisterAccountForm {
  form = new FormGroup(
    {
      username: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, usernameValidator],
      }),
      email: new FormControl('', {
        nonNullable: true,
        validators: [Validators.email, Validators.required, emailValidator],
      }),
      password: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, passwordValidator],
      }),
      passwordConfirmation: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required],
      }),
    },
    { validators: [matchingFieldsValidator('password', 'passwordConfirmation')] },
  );

  onSubmit() {
    // TODO: implement register account form
  }
}
