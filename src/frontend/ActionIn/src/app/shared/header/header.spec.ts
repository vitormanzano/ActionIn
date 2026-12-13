import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Header } from './header';

describe('Header', () => {
  let component: Header;
  let fixture: ComponentFixture<Header>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Header],
    }).compileComponents();

    fixture = TestBed.createComponent(Header);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('image', 'logo.png');
    fixture.componentRef.setInput('imageAlternativeText', 'ActionIn logo');
    fixture.componentRef.setInput('title', 'Login');
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render the title and the image with its alternative text', () => {
    const element = fixture.nativeElement as HTMLElement;
    const image = element.querySelector('img');

    expect(element.querySelector('h1')?.textContent).toContain('Login');
    expect(image?.getAttribute('src')).toBe('logo.png');
    expect(image?.getAttribute('alt')).toBe('ActionIn logo');
  });
});
