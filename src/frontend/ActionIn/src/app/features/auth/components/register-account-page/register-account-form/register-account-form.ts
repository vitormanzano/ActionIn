import { ChangeDetectionStrategy, Component } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  FormGroupDirective,
  NgForm,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { ErrorStateMatcher } from '@angular/material/core';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { usernameValidator } from '../../../validators/username.validator';
import { emailValidator } from '../../../validators/email.validator';
import { passwordValidator } from '../../../validators/password.validator';
import { matchingFieldsValidator } from '../../../validators/matching-fields.validator';

/** Shows the confirmation field in error when the passwords differ, not only when it is invalid. */
class PasswordConfirmationErrorStateMatcher implements ErrorStateMatcher {
  isErrorState(control: AbstractControl | null, form: FormGroupDirective | NgForm | null): boolean {
    const mismatch = form?.hasError('fieldsMismatch') ?? false;
    return !!control && (control.invalid || mismatch) && (control.touched || !!form?.submitted);
  }
}

@Component({
  imports: [ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatButtonModule],
  selector: 'app-register-account-form',
  styleUrl: './register-account-form.css',
  templateUrl: './register-account-form.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegisterAccountForm {
  protected readonly confirmationMatcher = new PasswordConfirmationErrorStateMatcher();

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
