import { Component, inject } from '@angular/core';
import { AuthService } from '@abp/ng.core';
import { RouterLink } from '@angular/router';
import { NotificationsDropdown } from '../shared/components/notifications-dropdown/notifications-dropdown';

interface HomeDestination {
  name: string;
  country: string;
  image: string;
}

interface HomeSectionLink {
  label: string;
  description: string;
  route: string;
  icon: string;
}

@Component({
  selector: 'app-home',
  templateUrl: './home.component.html',
  styleUrls: ['./home.component.scss'],
  imports: [RouterLink, NotificationsDropdown],
})
export class HomeComponent {
  private authService = inject(AuthService);

  readonly destinations: HomeDestination[] = [
    { name: 'París', country: 'Francia', image: '/assets/images/suggested/Paris.jpg' },
    { name: 'Onanole', country: 'Canada', image: '/assets/images/suggested/Onanole.jpeg' },
    { name: 'Cancun', country: 'Mexico', image: '/assets/images/suggested/Cancun.jpg' },
    { name: 'Buenos Aires', country: 'Argentina', image: '/assets/images/suggested/BuenosAires.jpg' }
  ];

  readonly sections: HomeSectionLink[] = [
    { label: 'Destinos', description: 'Encontrá tu próximo lugar', route: '/cities', icon: 'bi bi-globe-americas' },
    { label: 'Experiencias', description: 'Historias de viajeros', route: '/experiences', icon: 'bi bi-journal-richtext' },
    { label: 'Reseñas', description: 'Opiniones y calificaciones', route: '/reviews', icon: 'bi bi-star' },
    { label: 'Favoritos', description: 'Tus lugares guardados', route: '/favorites', icon: 'bi bi-heart' }
  ];

  get hasLoggedIn(): boolean {
    return this.authService.isAuthenticated
  }

  login() {
    this.authService.navigateToLogin();
  }
}
