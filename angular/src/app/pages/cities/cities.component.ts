import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common'; 
import { HttpErrorResponse } from '@angular/common/http';
import { ToasterService } from '@abp/ng.theme.shared'; 
import { RestService } from '@abp/ng.core';           
import { DestinationService } from '../../proxy/destinations/destination.service';
import type { CityDto } from '../../proxy/cities/models';
import { getCityImageUrl } from '../../shared/city-image-url';

interface SuggestedCity extends Omit<CityDto, 'id'> {
  id?: number;
  searchName: string;
}

@Component({
  selector: 'app-cities',
  standalone: true, 
  imports: [
    CommonModule,         
    ReactiveFormsModule   
  ],
  templateUrl: './cities.component.html',
  styleUrls: ['./cities.component.css']
})
export class CitiesComponent implements OnInit {

  searchForm!: FormGroup; 
  cities: any[] = [];
  featuredCities: SuggestedCity[] = [];
  private readonly suggestedCities: SuggestedCity[] = [
    { name: 'Paris', searchName: 'Paris', country: 'France', population: 2102650, latitude: 48.8566, longitude: 2.3522, imageUrl: '/assets/images/suggested/Paris.jpg' },
    { name: 'Roma', searchName: 'Rome', country: 'Italy', population: 2748109, latitude: 41.9028, longitude: 12.4964, imageUrl: '/assets/images/suggested/Roma.jpg' },
    { name: 'Tokio', searchName: 'Tokyo', country: 'Japan', population: 14047594, latitude: 35.6762, longitude: 139.6503, imageUrl: '/assets/images/suggested/Tokio.jpg' },
    { name: 'Buenos Aires', searchName: 'Buenos Aires', country: 'Argentina', population: 3120612, latitude: -34.6037, longitude: -58.3816, imageUrl: '/assets/images/suggested/BuenosAires.jpg' },
    { name: 'Nueva York', searchName: 'New York', country: 'United States', population: 8804190, latitude: 40.7128, longitude: -74.006, imageUrl: '/assets/images/suggested/NuevaYork.jpg' },
    { name: 'Londres', searchName: 'London', country: 'United Kingdom', population: 8866180, latitude: 51.5072, longitude: -0.1276, imageUrl: '/assets/images/suggested/Londres.jpg' }
  ];
  countries = [
    { name: 'Argentina', code: 'AR' },
    { name: 'Australia', code: 'AU' },
    { name: 'Bolivia', code: 'BO' },
    { name: 'Brasil', code: 'BR' },
    { name: 'Canadá', code: 'CA' },
    { name: 'Chile', code: 'CL' },
    { name: 'China', code: 'CN' },
    { name: 'Colombia', code: 'CO' },
    { name: 'Costa Rica', code: 'CR' },
    { name: 'Ecuador', code: 'EC' },
    { name: 'España', code: 'ES' },
    { name: 'Estados Unidos', code: 'US' },
    { name: 'Francia', code: 'FR' },
    { name: 'Alemania', code: 'DE' },
    { name: 'India', code: 'IN' },
    { name: 'Indonesia', code: 'ID' },
    { name: 'Italia', code: 'IT' },
    { name: 'Japón', code: 'JP' },
    { name: 'México', code: 'MX' },
    { name: 'Nueva Zelanda', code: 'NZ' },
    { name: 'Países Bajos', code: 'NL' },
    { name: 'Paraguay', code: 'PY' },
    { name: 'Perú', code: 'PE' },
    { name: 'Portugal', code: 'PT' },
    { name: 'Reino Unido', code: 'GB' },
    { name: 'Sudáfrica', code: 'ZA' },
    { name: 'Uruguay', code: 'UY' },
    { name: 'Venezuela', code: 'VE' }
  ];
  favoriteCityIds: Set<string | number> = new Set();
  loading = false;
  hasSearched: boolean = false;

  constructor(
    private fb: FormBuilder,
    private destinationService: DestinationService,
    private restService: RestService, 
    private toaster: ToasterService
  ) {}

  ngOnInit(): void {
    this.buildForm();
    this.loadFavorites();
    this.loadFeaturedCities(); // Cargar ciudades destacadas/muestra
  }

  buildForm() {
    this.searchForm = this.fb.group({
      name: [''],          
      country: [''],
      minPopulation: [null]  
    });
  }
  loadFeaturedCities(): void {
    this.featuredCities = this.suggestedCities;
  }

  // Carga de favoritos normalizando IDs y Nombres en minúsculas
  loadFavorites(): void {
    this.restService.request<any, any[]>({
      method: 'GET',
      url: '/api/app/favorites'
    }).subscribe({
      next: (data) => {
        if (data && Array.isArray(data)) {
          const identifiers = data.flatMap(f => [
            f.destinoId,
            f.id,
            (f.nombre || f.name || f.ubicacion || '').toLowerCase().trim()
          ]).filter(Boolean);

          this.favoriteCityIds = new Set(identifiers);
        }
      },
      error: (err) => console.error('Error al cargar la lista de favoritos', err)
    });
  }

  // Validación de Filtros
  isSearchInvalid(): boolean {
    if (!this.searchForm) return true;

    const { name, country } = this.searchForm.value;

    const nameStr = (name || '').trim();
    const countryStr = (country || '').trim();

    return !nameStr && !countryStr;
  }

  // Búsqueda limpia sin líneas duplicadas
  // Búsqueda limpia enviando minPopulation y normalizando el país a formato ISO
  search() {
    if (this.isSearchInvalid()) return;

    this.loading = true;
    this.hasSearched = false;
    this.cities = [];

    const { name, country, minPopulation } = this.searchForm.value;

    this.destinationService.searchCities({
      partialName: (name || '').trim() || undefined,
      pais: country || undefined,
      poblacionMinima: minPopulation ? Number(minPopulation) : undefined
    }).subscribe({
      next: (response: any) => {
        this.cities = response.cities || response.items || response || [];
        this.loading = false;
        this.hasSearched = true;
      },
      error: (error: HttpErrorResponse) => {
        console.error(error);
        this.showSearchError(error);
        this.loading = false;
        this.hasSearched = true;
      }
    });
  }

  // Verificación flexible por ID y por Nombre de la ciudad
  isAlreadySaved(city: any): boolean {
    if (!city) return false;

    const cityId = city.id || city.wikiDataId;
    const cityNames = [
      city.name,
      'searchName' in city ? city.searchName : undefined
    ].map(name => (name || '').toLowerCase().trim()).filter(Boolean);

    return this.favoriteCityIds.has(cityId) || cityNames.some(name => this.favoriteCityIds.has(name));
  }

  getImageUrl(city: CityDto | SuggestedCity): string {
    return getCityImageUrl(city.imageUrl, city.id);
  }

  useFallbackImage(event: Event, city: CityDto | SuggestedCity): void {
    if (!(event.target instanceof HTMLImageElement)) return;

    const fallbackUrl = getCityImageUrl(undefined, city.id);
    if (!event.target.src.endsWith(fallbackUrl)) {
      event.target.src = fallbackUrl;
    }
  }

  // Guardar en favoritos y actualizar estado en tiempo real
  saveToFavorites(city: CityDto | SuggestedCity): void {
    if (this.isAlreadySaved(city)) return;

    this.loading = true;

    if ('searchName' in city) {
      this.destinationService.searchCities({ partialName: city.searchName }).subscribe({
        next: (response) => {
          const cityFromGeoDb = response.cities.find(result =>
            result.name?.trim().toLowerCase() === city.searchName.toLowerCase() &&
            result.country?.trim().toLowerCase() === city.country?.toLowerCase()
          );
          if (!cityFromGeoDb) {
            this.toaster.error(`No se encontró ${city.name} en GeoDB.`);
            this.loading = false;
            return;
          }
          this.importCityToFavorites(
            cityFromGeoDb.id,
            city.name || cityFromGeoDb.name || city.searchName,
            cityFromGeoDb.name || city.searchName
          );
        },
        error: (error: HttpErrorResponse) => {
          console.error(error);
          this.showSearchError(error);
          this.loading = false;
        }
      });
      return;
    }

    this.importCityToFavorites(city.id, city.name || 'la ciudad');
  }

  private importCityToFavorites(cityId: number, displayName: string, canonicalName = displayName): void {
    this.destinationService.importFromGeoDb(cityId).subscribe({
      next: (destinoGuardado: any) => {
        const destinoId = destinoGuardado.id || destinoGuardado;

        this.restService.request<any, void>({
          method: 'POST',
          url: `/api/app/favorites/agregar/${destinoId}`
        }).subscribe({
          next: () => {
            this.toaster.success(`¡${displayName} se guardó en tus favoritos!`);

            // Agrega al Set inmediatamente para deshabilitar el botón en pantalla
            this.favoriteCityIds.add(cityId);
            this.favoriteCityIds.add(displayName.toLowerCase().trim());
            this.favoriteCityIds.add(canonicalName.toLowerCase().trim());

            this.loading = false;
          },
          error: (err) => {
            console.error(err);
            this.toaster.error('Error al agregar a mis favoritos.');
            this.loading = false;
          }
        });

      },
      error: (err) => {
        console.error(err);
        this.toaster.error('Error al guardar el destino en la base de datos.');
        this.loading = false;
      }
    });
  }

  private showSearchError(error: HttpErrorResponse): void {
    const message = error.error?.error?.message || error.error?.message;
    this.toaster.error(
      error.status === 429
        ? 'Demasiadas consultas, reintentá en unos segundos'
        : message || 'Error al consultar la API externa.'
    );
  }
}