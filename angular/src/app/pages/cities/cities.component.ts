import { Component, OnInit } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ToasterService } from '@abp/ng.theme.shared';
import { RestService } from '@abp/ng.core';
import { DestinationService } from '../../proxy/destinations/destination.service';
import type { CityDto, CityRegionDto, CitySearchRequestDto } from '../../proxy/cities/models';
import { getCityImageUrl } from '../../shared/city-image-url';

interface SuggestedCity extends Omit<CityDto, 'id'> {
  id?: number;
  searchName: string;
}

@Component({
  selector: 'app-cities',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './cities.component.html',
  styleUrls: ['./cities.component.css']
})
export class CitiesComponent implements OnInit {
  searchForm!: FormGroup;
  cities: CityDto[] = [];
  featuredCities: SuggestedCity[] = [];
  readonly countries = [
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
  regions: CityRegionDto[] = [];
  favoriteCityIds: Set<string | number> = new Set();
  selectedCity: CityDto | SuggestedCity | null = null;
  loading = false;
  loadingRegions = false;
  loadingCityDetails = false;
  hasSearched = false;

  private readonly suggestedCities: SuggestedCity[] = [
    { name: 'Paris', searchName: 'Paris', country: 'France', population: 2102650, latitude: 48.8566, longitude: 2.3522, imageUrl: '/assets/images/suggested/Paris.jpg' },
    { name: 'Onanole', searchName: 'Onanole', country: 'Canada', population: 30000, latitude: 49.2827, longitude: -123.1207, imageUrl: '/assets/images/suggested/Onanole.jpeg' },
    { name: 'Cancun', searchName: 'Cancun', country: 'Mexico', population: 60000, latitude: 21.1619, longitude: -86.8515, imageUrl: '/assets/images/suggested/Cancun.jpg' },
    { name: 'Buenos Aires', searchName: 'Buenos Aires', country: 'Argentina', population: 3120612, latitude: -34.6037, longitude: -58.3816, imageUrl: '/assets/images/suggested/BuenosAires.jpg' },
    { name: 'Nueva York', searchName: 'New York', country: 'United States', population: 8804190, latitude: 40.7128, longitude: -74.006, imageUrl: '/assets/images/suggested/NuevaYork.jpg' },
    { name: 'Paraná', searchName: 'Parana', country: 'Argentina', population: 247863, latitude: -31.7327, longitude: -60.5289, imageUrl: '/assets/images/suggested/Parana.avif' }
  ];

  constructor(
    private fb: FormBuilder,
    private destinationService: DestinationService,
    private restService: RestService,
    private toaster: ToasterService
  ) {}

  ngOnInit(): void {
    this.buildForm();
    this.loadFavorites();
    this.loadFeaturedCities();
  }

  buildForm(): void {
    this.searchForm = this.fb.group({
      name: [''],
      country: [''],
      region: [''],
      minPopulation: [null]
    });
  }

  loadFeaturedCities(): void {
    this.featuredCities = [...this.suggestedCities];
  }

  onCountryChanged(): void {
    const countryCode = this.searchForm.get('country')?.value as string;
    this.searchForm.patchValue({ region: '' });
    this.regions = [];
    if (!countryCode) {
      this.loadingRegions = false;
      return;
    }

    this.loadingRegions = true;
    this.destinationService.getRegions(countryCode).subscribe({
      next: regions => {
        this.regions = regions || [];
        this.loadingRegions = false;
      },
      error: (error: HttpErrorResponse) => {
        const message = error.error?.error?.message || error.error?.message;
        this.toaster.error(message || 'No se pudieron cargar las regiones de ese país.');
        this.loadingRegions = false;
      }
    });
  }

  loadFavorites(): void {
    this.restService.request<any, any[]>({
      method: 'GET',
      url: '/api/app/favorites'
    }).subscribe({
      next: data => {
        if (Array.isArray(data)) {
          const identifiers = data.flatMap(favorite => [
            favorite.destinoId,
            favorite.id,
            (favorite.nombre || favorite.name || favorite.ubicacion || '').toLowerCase().trim()
          ]).filter(Boolean);
          this.favoriteCityIds = new Set(identifiers);
        }
      },
      error: error => console.error('Error al cargar la lista de favoritos', error)
    });
  }

  isSearchInvalid(): boolean {
    if (!this.searchForm) return true;

    const { name, country, region, minPopulation } = this.searchForm.value;
    const hasValidName = (name || '').trim().length >= 3;
    const hasCountry = Boolean((country || '').trim());
    const hasRegion = Boolean((region || '').trim());
    const population = Number(minPopulation);
    const hasMinimumPopulation = Number.isFinite(population) && population > 0;

    return !hasValidName && !hasCountry && !hasRegion && !hasMinimumPopulation;
  }

  search(): void {
    if (this.isSearchInvalid()) return;

    this.loading = true;
    this.hasSearched = false;
    this.cities = [];

    const { name, country, region, minPopulation } = this.searchForm.value;
    const population = Number(minPopulation);
    const request: CitySearchRequestDto = {
      partialName: (name || '').trim() || undefined,
      pais: country || undefined,
      region: region || undefined,
      poblacionMinima: Number.isFinite(population) && population > 0 ? population : undefined
    };

    this.destinationService.searchCities(request).subscribe({
      next: response => {
        this.cities = response.cities || [];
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

  isAlreadySaved(city: CityDto | SuggestedCity): boolean {
    const cityId = city.id || city.wikiDataId;
    const cityNames = [
      city.name,
      'searchName' in city ? city.searchName : undefined
    ].map(name => (name || '').toLowerCase().trim()).filter(Boolean);

    return this.favoriteCityIds.has(cityId || '') ||
      cityNames.some(name => this.favoriteCityIds.has(name));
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

  openCityDetails(city: CityDto | SuggestedCity): void {
    this.selectedCity = { ...city };
    if ('searchName' in city) return;

    this.loadingCityDetails = true;
    this.destinationService.getCityDetails(city.id).subscribe({
      next: details => {
        if (this.selectedCity?.id === city.id) {
          this.selectedCity = { ...city, ...details, imageUrl: city.imageUrl || details.imageUrl };
        }
        this.loadingCityDetails = false;
      },
      error: (error: HttpErrorResponse) => {
        this.showSearchError(error);
        this.loadingCityDetails = false;
      }
    });
  }

  closeCityDetails(): void {
    this.selectedCity = null;
    this.loadingCityDetails = false;
  }

  saveToFavorites(city: CityDto | SuggestedCity): void {
    if (this.isAlreadySaved(city)) return;
    this.loading = true;

    if ('searchName' in city) {
      this.destinationService.searchCities({ partialName: city.searchName }).subscribe({
        next: response => {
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
      next: destination => {
        this.restService.request<any, void>({
          method: 'POST',
          url: `/api/app/favorites/agregar/${destination.id}`
        }).subscribe({
          next: () => {
            this.toaster.success(`¡${displayName} se guardó en tus favoritos!`);
            this.favoriteCityIds.add(cityId);
            this.favoriteCityIds.add(displayName.toLowerCase().trim());
            this.favoriteCityIds.add(canonicalName.toLowerCase().trim());
            this.loading = false;
          },
          error: error => {
            console.error(error);
            this.toaster.error('Error al agregar a mis favoritos.');
            this.loading = false;
          }
        });
      },
      error: error => {
        console.error(error);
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
