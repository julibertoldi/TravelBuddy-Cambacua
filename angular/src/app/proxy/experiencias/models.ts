import type { CreationAuditedEntityDto } from '@abp/ng.core';

export enum ExperienciaValoracion {
  Mala = 0,
  Regular = 1,
  Buena = 2,
  MuyBuena = 3,
  Excelente = 4,
}

export enum ExperienciaCategoria {
  Positiva = 1,
  Neutral = 2,
  Negativa = 3,
}

export interface CreateUpdateExperienciaDto {
  destinoId: string;
  titulo: string;
  contenido: string;
  valoracion: ExperienciaValoracion;
  palabrasClave?: string;
}

export interface ExperienciaDto extends CreationAuditedEntityDto<string> {
  destinoId?: string;
  usuarioId?: string;
  titulo?: string;
  contenido?: string;
  valoracion?: ExperienciaValoracion;
  palabrasClave?: string;
  autorNombre?: string;
  autorFotoUrl?: string;
}

export interface ExperienciaGetListInput {
  destinoId?: string;
  categoria?: ExperienciaCategoria;
  palabrasClave?: string;
  sorting?: string;
  skipCount?: number;
  maxResultCount?: number;
}
