import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { NotificationService } from '../../services/notification.service';

import { NotificationsDropdown } from './notifications-dropdown';

describe('NotificationsDropdown', () => {
  let component: NotificationsDropdown;
  let fixture: ComponentFixture<NotificationsDropdown>;
  let notificationService: jasmine.SpyObj<NotificationService>;

  beforeEach(async () => {
    notificationService = jasmine.createSpyObj<NotificationService>(
      'NotificationService', ['getUpcomingFavoriteEvents']);
    notificationService.getUpcomingFavoriteEvents.and.returnValue(of([{
      nombreDestino: 'Buenos Aires',
      tituloEvento: 'Concierto',
      fechaEvento: '2026-12-10T20:00:00Z',
      eventUrl: 'https://tickets.example/event'
    }]));

    await TestBed.configureTestingModule({
      imports: [NotificationsDropdown],
      providers: [{ provide: NotificationService, useValue: notificationService }]
    })
    .compileComponents();

    fixture = TestBed.createComponent(NotificationsDropdown);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('shows upcoming favorite events using the API DTO fields', () => {
    component.toggleDropdown();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Buenos Aires');
    expect(fixture.nativeElement.textContent).toContain('Concierto');
    expect(fixture.nativeElement.querySelector('.event-link').href)
      .toBe('https://tickets.example/event');
  });
});
