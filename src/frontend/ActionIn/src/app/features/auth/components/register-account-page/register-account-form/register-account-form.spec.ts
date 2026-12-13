import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RegisterAccountForm } from './register-account-form';

describe('RegisterAccountForm', () => {
  let component: RegisterAccountForm;
  let fixture: ComponentFixture<RegisterAccountForm>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RegisterAccountForm],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(RegisterAccountForm);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
