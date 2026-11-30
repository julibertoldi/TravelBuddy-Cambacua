import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { RestService, ConfigStateService } from '@abp/ng.core';
import { ActivatedRoute } from '@angular/router';
import { DestinationService } from '../../proxy/destinations/destination.service';
import { getCityImageUrl } from '../../shared/city-image-url';

interface Destination {
  id: string;
  nombre: string;
  descripcion: string;
  ubicacion: string;
  precio: number;
  imagenUrl: string;
  geoDbCityId?: number;
  disponible: boolean;
}

interface Review {
  id: string;
  destinoId: string;
  usuarioId: string;
  estrellas: number;
  titulo: string;
  comentario: string;
  palabrasClave: string;
  creationTime: string;
  autorNombre: string;
  autorFotoUrl: string | null;
}

interface Promedio {
  promedio: number;
  totalCalificaciones: number;
}

@Component({
  selector: 'app-reviews',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, RouterLink],
  templateUrl: './reviews.component.html',
  styleUrls: ['./reviews.component.scss']
})
export class ReviewsComponent implements OnInit {
  destinations: Destination[] = [];
  selectedDestination: Destination | null = null;
  reviews: Review[] = [];
  promedio: Promedio = { promedio: 0, totalCalificaciones: 0 };
  
  reviewForm: FormGroup;
  isEditing = false;
  editingReviewId: string | null = null;
  currentUserId: string | null = null;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  // Rating input state
  hoveredStars = 0;
  selectedStars = 0;
  private requestedDestinationId: string | null = null;

  constructor(
    private restService: RestService,
    private configState: ConfigStateService,
    private destinationService: DestinationService,
    private fb: FormBuilder,
    private route: ActivatedRoute
  ) {
    this.reviewForm = this.fb.group({
      estrellas: [0, [Validators.required, Validators.min(1), Validators.max(5)]],
      titulo: ['', [Validators.required, Validators.maxLength(200)]],
      comentario: ['', [Validators.required, Validators.maxLength(2000)]],
      palabrasClave: ['', [Validators.maxLength(200)]]
    });
  }

  ngOnInit(): void {
    this.route.queryParamMap.subscribe(params => {
      this.requestedDestinationId = params.get('destinoId');
      this.selectRequestedDestination();
    });
    this.loadDestinations();
    this.currentUserId = this.getCurrentUserId();
  }

  getCurrentUserId(): string | null {
    const currentUser = this.configState.getOne('currentUser');
    return currentUser?.id ?? null;
  }

  getImageUrl(destination: Destination): string {
    return getCityImageUrl(destination.imagenUrl, destination.geoDbCityId);
  }

  loadDestinations(): void {
    this.loadDestinationPage(0, []);
  }

  private loadDestinationPage(skipCount: number, accumulated: Destination[]): void {
    this.destinationService.getList({ skipCount, maxResultCount: 100 }).subscribe({
      next: (page) => {
        const destinations = accumulated.concat(page.items.map((destination) => ({
          id: destination.id ?? '',
          nombre: destination.nombre ?? 'Sin nombre',
          descripcion: destination.descripcion ?? '',
          ubicacion: destination.ubicacion ?? 'Ubicación no especificada',
          precio: destination.precio ?? 0,
          imagenUrl: destination.imagenUrl ?? '',
          geoDbCityId: destination.geoDbCityId,
          disponible: destination.disponible ?? false
        })));

        if (destinations.length < page.totalCount && page.items.length > 0) {
          this.loadDestinationPage(destinations.length, destinations);
          return;
        }

        this.errorMessage = null;
        this.destinations = destinations;

        if (this.destinations.length > 0) {
          const requestedDestination = this.destinations.find(
            destination => destination.id === this.requestedDestinationId
          );
          this.selectDestination(requestedDestination ?? this.destinations[0]);
        } else {
          this.selectedDestination = null;
          this.reviews = [];
        }
      },
      error: () => {
        this.errorMessage = 'Error al cargar los destinos.';
      }
    });
  }

  private selectRequestedDestination(): void {
    if (!this.requestedDestinationId) {
      return;
    }

    const destination = this.destinations.find(
      item => item.id === this.requestedDestinationId
    );
    if (destination && destination.id !== this.selectedDestination?.id) {
      this.selectDestination(destination);
    }
  }

  selectDestination(destination: Destination): void {
    this.selectedDestination = destination;
    this.cancelEdit();
    this.errorMessage = null;
    this.successMessage = null;

    if (destination) {
      this.reviews = [];
      this.promedio = { promedio: 0, totalCalificaciones: 0 };
      this.loadReviewsAndPromedio(destination.id);
    }
  }

  loadReviewsAndPromedio(destinoId: string): void {
    // Load reviews with casing normalization
    this.restService.request<any, any>({
      method: 'GET',
      url: `/api/app/calificacion?destinoId=${destinoId}`
    }).subscribe({
      next: (response) => {
        const rawItems = response.items || response;
        this.reviews = rawItems.map((r: any) => ({
          id: r.id || r.Id,
          destinoId: r.destinoId || r.DestinoId,
          usuarioId: r.usuarioId || r.UsuarioId || r.userId || r.UserId,
          estrellas: r.estrellas ?? r.Estrellas ?? 0,
          titulo: r.titulo || r.Titulo || '',
          comentario: r.comentario || r.Comentario || '',
          palabrasClave: r.palabrasClave || r.PalabrasClave || '',
          creationTime: r.creationTime || r.CreationTime || '',
          autorNombre: r.autorNombre || r.AutorNombre || '',
          autorFotoUrl: r.autorFotoUrl ?? r.AutorFotoUrl ?? null
        }));
      },
      error: (err) => {
        this.errorMessage = 'Error al cargar las reseñas.';
      }
    });

    // Load average
    this.restService.request<Promedio, any>({
      method: 'GET',
      url: '/api/app/calificaciones-custom/promedio-por-destino',
      params: { destinoId: destinoId }
    }).subscribe({
      next: (response) => {
        this.promedio = response;
      },
      error: (err) => {
        console.error('Error loading promedio:', err);
      }
    });
  }
  
  setStars(stars: number): void {
    this.selectedStars = stars;
    this.reviewForm.patchValue({ estrellas: stars });
  }

  hoverStars(stars: number): void {
    this.hoveredStars = stars;
  }

  clearHover(): void {
    this.hoveredStars = 0;
  }

  getStarArray(count: number): number[] {
    return Array(count).fill(0);
  }

  getEmptyStarArray(rating: number): number[] {
    const emptyCount = Math.max(0, 5 - Math.round(rating));
    return Array(emptyCount).fill(0);
  }

  onSubmit(): void {
    if (this.reviewForm.invalid || !this.selectedDestination) {
      return;
    }

    const { estrellas, titulo, comentario, palabrasClave } = this.reviewForm.value;
    const destinoId = this.selectedDestination.id;

    if (this.isEditing && this.editingReviewId) {
      // Actualizar registro existente seleccionado
      const body = { destinoId, estrellas, titulo, comentario, palabrasClave };
      this.restService.request<any, any>({
        method: 'PUT',
        url: `/api/app/calificacion/${this.editingReviewId}`,
        body
      }).subscribe({
        next: () => {
          this.successMessage = 'Calificación actualizada correctamente.';
          this.errorMessage = null;
          this.cancelEdit();
          this.loadReviewsAndPromedio(destinoId);
        },
        error: (err) => {
          this.errorMessage = err.error?.error?.message || 'Error al actualizar la calificación.';
        }
      });
    } else {
      // Crear nueva entrada en la bitácora
      const body = { destinoId, estrellas, titulo, comentario, palabrasClave };
      this.restService.request<any, any>({
        method: 'POST',
        url: '/api/app/calificacion',
        body
      }).subscribe({
        next: () => {
          this.successMessage = 'Calificación publicada correctamente.';
          this.errorMessage = null;
          this.cancelEdit();
          this.loadReviewsAndPromedio(destinoId);
        },
        error: (err) => {
          this.errorMessage = err.error?.error?.message || 'Error al publicar la calificación.';
        }
      });
    }
  }

  editReview(review: Review): void {
    this.isEditing = true;
    this.editingReviewId = review.id;
    this.selectedStars = review.estrellas; 
    this.reviewForm.setValue({
      estrellas: review.estrellas,
      titulo: review.titulo,
      comentario: review.comentario,
      palabrasClave: review.palabrasClave || ''
    });
  }

  cancelEdit(): void {
    this.isEditing = false;
    this.editingReviewId = null;
    this.selectedStars = 0;
    this.reviewForm.reset({ estrellas: 0, titulo: '', comentario: '', palabrasClave: '' });
  }

  deleteReview(reviewId: string): void {
    if (!reviewId) {
      this.errorMessage = 'No se encontró el ID de la reseña para eliminar.';
      return;
    }

    if (!confirm('¿Estás seguro de que quieres eliminar esta calificación?')) {
      return;
    }

    this.restService.request<any, any>({
      method: 'DELETE',
      url: `/api/app/calificacion/${reviewId}`
    }).subscribe({
      next: () => {
        this.successMessage = 'Calificación eliminada correctamente.';
        this.errorMessage = null;
        if (this.selectedDestination) {
          this.loadReviewsAndPromedio(this.selectedDestination.id);
        }
      },
      error: (err) => {
        this.errorMessage = 'Error al eliminar la calificación.';
      }
    });
  }

  hasReviews(): boolean {
    return this.reviews && this.reviews.length > 0;
  }

  hasReviewed(): boolean {
    if (!this.currentUserId || !this.reviews) {
      return false;
    }
    return this.reviews.some(r => r.usuarioId === this.currentUserId);
  }

}
