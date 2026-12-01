import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RestService } from '@abp/ng.core';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { FavoritesComponent } from './favorites';

describe('Favorites', () => {
  let component: FavoritesComponent;
  let fixture: ComponentFixture<FavoritesComponent>;
  let restService: jasmine.SpyObj<RestService>;

  beforeEach(async () => {
    restService = jasmine.createSpyObj<RestService>('RestService', ['request']);
    restService.request.and.returnValue(of([]));

    await TestBed.configureTestingModule({
      imports: [FavoritesComponent],
      providers: [provideRouter([]), { provide: RestService, useValue: restService }]
    })
    .compileComponents();

    fixture = TestBed.createComponent(FavoritesComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
