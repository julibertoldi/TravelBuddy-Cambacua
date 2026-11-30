
export interface CityDetailDto extends CityDto {}

export interface CityRegionDto {
  code: string;
  name: string;
}

export interface CityDto {
  id: number;
  wikiDataId?: string;
  name?: string;
  country?: string;
  region?: string;
  population: number;
  latitude: number;
  longitude: number;
  imageUrl?: string;
}

export interface CitySearchRequestDto {
  partialName?: string;
  pais?: string;
  region?: string;
  poblacionMinima?: number;
}

export interface CitySearchResultDto {
  cities: CityDto[];
}
