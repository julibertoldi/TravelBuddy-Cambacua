import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common'; 
import { ToasterService } from '@abp/ng.theme.shared'; 
import { RestService } from '@abp/ng.core';           
import { DestinationService } from '../../proxy/destinations/destination.service';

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
  featuredCities: any[] = [];
  regions: { code: string; name: string }[] = [];
  favoriteCityIds: Set<string | number> = new Set();
  selectedCity: any = null;
  loading = false;
  loadingFeatured = false;
  loadingRegions = false;
  loadingCityDetails = false;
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
    this.loadFeaturedCities();
  }

  buildForm() {
    this.searchForm = this.fb.group({
      name: [''],          
      country: [''],        
      region: [''],          
      minPopulation: [null]  
    });
  }
  loadFeaturedCities(): void {
    this.featuredCities = [
      { id: 'featured-buenos-aires', name: 'Buenos Aires', country: 'Argentina', region: 'Buenos Aires', population: 3075646, latitude: -34.6037, longitude: -58.3816, isStatic: true },
      { id: 'featured-cordoba', name: 'Córdoba', country: 'Argentina', region: 'Córdoba', population: 1391000, latitude: -31.4201, longitude: -64.1888, isStatic: true },
      { id: 'featured-rosario', name: 'Rosario', country: 'Argentina', region: 'Santa Fe', population: 948312, latitude: -32.9442, longitude: -60.6505, isStatic: true },
      { id: 'featured-mendoza', name: 'Mendoza', country: 'Argentina', region: 'Mendoza', population: 115041, latitude: -32.8895, longitude: -68.8458, isStatic: true },
      { id: 'featured-salta', name: 'Salta', country: 'Argentina', region: 'Salta', population: 535303, latitude: -24.7821, longitude: -65.4232, isStatic: true },
      { id: 'featured-bariloche', name: 'San Carlos de Bariloche', country: 'Argentina', region: 'Río Negro', population: 133500, latitude: -41.1335, longitude: -71.3103, isStatic: true }
    ];
  }

  onCountryChanged(): void {
    const countryCode = this.normalizeCountryCode(this.searchForm.get('country')?.value);
    this.searchForm.patchValue({ region: '' });
    this.regions = [];
    if (!countryCode) return;

    this.loadingRegions = true;
    this.destinationService.getRegions(countryCode).subscribe({
      next: (regions) => {
        this.regions = regions || [];
        this.loadingRegions = false;
      },
      error: () => {
        this.toaster.error('No se pudieron cargar las regiones de ese país.');
        this.loadingRegions = false;
      }
    });
  }

  private normalizeCountryCode(country: string | null | undefined): string {
    const value = (country || '').trim();
    if (value.toLowerCase() === 'argentina') return 'AR';
    if (value.toLowerCase() === 'estados unidos' || value.toLowerCase() === 'united states') return 'US';
    return value.toUpperCase();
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

    const { name, country, region, minPopulation } = this.searchForm.value;

    const nameStr = (name || '').trim();
    const countryStr = (country || '').trim();
    const regionStr = (region || '').trim();

    if (!nameStr && !countryStr && !regionStr && !minPopulation) {
      return true;
    }

    const hasValidMinLength = nameStr.length >= 3 || countryStr.length >= 3 || regionStr.length >= 3 || minPopulation > 0;

    return !hasValidMinLength;
  }

  // Búsqueda limpia sin líneas duplicadas
  // Búsqueda limpia enviando minPopulation y normalizando el país a formato ISO
  search() {
    if (this.isSearchInvalid()) return;

    this.loading = true;
    this.hasSearched = false;
    this.cities = [];

    const { name, country, region, minPopulation } = this.searchForm.value;

    // Normalizar país básico a código ISO si escriben el nombre común
    const countryCode = this.normalizeCountryCode(country);

this.destinationService.searchCities({ 
      partialName: name || 'a', 
      pais: countryCode || undefined, 
      region: region || undefined,
      poblacionMinima: minPopulation ? Number(minPopulation) : undefined
    }).subscribe({
      next: (response: any) => {
        this.cities = response.cities || response.items || response || [];
        this.loading = false;
        this.hasSearched = true;
      },
      error: () => {
        this.toaster.error('Error al consultar la API externa.');
        this.loading = false;
        this.hasSearched = true;
      }
    });
  }

  // Verificación flexible por ID y por Nombre de la ciudad
  isAlreadySaved(city: any): boolean {
    if (!city) return false;

    const cityId = city.id || city.wikiDataId;
    const cityName = (city.name || city.nombre || '').toLowerCase().trim();

    return this.favoriteCityIds.has(cityId) || this.favoriteCityIds.has(cityName);
  }

  openCityDetails(city: any): void {
    this.selectedCity = { ...city };
    if (city.isStatic) return;

    this.loadingCityDetails = true;
    this.destinationService.getCityDetails(city.id).subscribe({
      next: (details: any) => {
        if (this.selectedCity?.id === city.id) {
          this.selectedCity = { ...city, ...details, imageUrl: city.imageUrl || details.imageUrl };
        }
        this.loadingCityDetails = false;
      },
      error: () => {
        this.toaster.error('No se pudo cargar el detalle de la ciudad.');
        this.loadingCityDetails = false;
      }
    });
  }

  closeCityDetails(): void {
    this.selectedCity = null;
  }

  getCityImageUrl(city: any): string {
    return city?.imageUrl || 'https://images.unsplash.com/photo-1500382017468-9049fed747ef?w=400';
  }

  // Guardar en favoritos y actualizar estado en tiempo real
  saveToFavorites(city: any) {
    if (this.isAlreadySaved(city)) return;

    this.loading = true;

    const saveDestination = city.isStatic
      ? this.destinationService.create({
          nombre: city.name,
          descripcion: `Destino sugerido local (${city.country})`,
          ubicacion: city.region || '',
          country: city.country,
          precio: 0,
          imagenUrl: this.getCityImageUrl(city),
          disponible: true,
          population: city.population || 0,
          latitude: city.latitude || 0,
          longitude: city.longitude || 0
        })
      : this.destinationService.importFromGeoDb(city.id);

    saveDestination.subscribe({
      next: (destinoGuardado: any) => {
        const destinoId = destinoGuardado.id || destinoGuardado;

        this.restService.request<any, void>({
          method: 'POST',
          url: `/api/app/favorites/agregar/${destinoId}`
        }).subscribe({
          next: () => {
            this.toaster.success(`¡${city.name} se guardó en tus favoritos!`);

            // Agrega al Set inmediatamente para deshabilitar el botón en pantalla
            const cityId = city.id || city.wikiDataId;
            const cityName = (city.name || city.nombre || '').toLowerCase().trim();
            if (cityId) this.favoriteCityIds.add(cityId);
            if (cityName) this.favoriteCityIds.add(cityName);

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
}