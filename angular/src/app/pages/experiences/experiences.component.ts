import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';

import { ListService, PagedResultDto, ConfigStateService } from '@abp/ng.core';
import {
  Confirmation,
  ConfirmationService,
  ThemeSharedModule,
} from '@abp/ng.theme.shared';
import { NgbModule } from '@ng-bootstrap/ng-bootstrap';

import {
  CreateUpdateExperienciaDto,
  ExperienciaCategoria,
  ExperienciaDto,
  ExperienciaGetListInput,
  ExperienciaService,
  ExperienciaValoracion,
} from '../../proxy/experiencias';

import { FavoriteService } from '../../proxy/controllers/favorite.service';

@Component({
  selector: 'app-experiences',
  templateUrl: './experiences.component.html',
  styleUrls: ['./experiences.component.scss'],
  imports: [CommonModule, ReactiveFormsModule, ThemeSharedModule, NgbModule],
  providers: [ListService],
})
export class ExperiencesComponent implements OnInit {
  experiences: PagedResultDto<ExperienciaDto> = {
    items: [],
    totalCount: 0,
  };

  filterForm!: FormGroup;
  form!: FormGroup;
  isModalOpen = false;
  selectedExperienceId?: string;
  destinos: { id: string; nombre: string }[] = [];

  readonly valoraciones = [
    { value: ExperienciaValoracion.Mala, label: 'Mala' },
    { value: ExperienciaValoracion.Regular, label: 'Regular' },
    { value: ExperienciaValoracion.Buena, label: 'Buena' },
    { value: ExperienciaValoracion.MuyBuena, label: 'Muy buena' },
    { value: ExperienciaValoracion.Excelente, label: 'Excelente' },
  ];

  readonly categorias = [
    { value: ExperienciaCategoria.Positiva, label: 'Positiva' },
    { value: ExperienciaCategoria.Neutral, label: 'Neutral' },
    { value: ExperienciaCategoria.Negativa, label: 'Negativa' },
  ];

  public readonly list = inject(ListService);
  private readonly experienciaService = inject(ExperienciaService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly configState = inject(ConfigStateService);
  private readonly favoriteService = inject(FavoriteService);

  get currentUserId(): string | undefined {
    return this.configState.getOne('currentUser')?.id;
  }

  ngOnInit(): void {
    this.buildFilterForm();
    this.buildForm();

    this.favoriteService.obtenerMisFavoritos().subscribe(favs => {
      this.destinos = favs.map(f => ({
        id: f.destinoId!,
        nombre: f.name ?? 'Sin nombre',
      }));
    });

    const experienceStreamCreator = (query: ExperienciaGetListInput) => {
      const filters = this.filterForm.value;

      return this.experienciaService.getList({
        ...query,
        destinoId: filters.destinoId || undefined,
        categoria: filters.categoria ? Number(filters.categoria) : undefined,
        palabrasClave: filters.palabrasClave || undefined,
      });
    };

    this.list.hookToQuery(experienceStreamCreator).subscribe(response => {
      this.experiences = response;
    });
  }

  private buildFilterForm(): void {
    this.filterForm = this.formBuilder.group({
      destinoId: [''],
      categoria: [null],
      palabrasClave: [''],
    });
  }

  private buildForm(): void {
    this.form = this.formBuilder.group({
      destinoId: ['', Validators.required],
      titulo: ['', [Validators.required, Validators.maxLength(200)]],
      contenido: ['', [Validators.required, Validators.maxLength(2000)]],
      valoracion: [null, Validators.required],
      palabrasClave: ['', Validators.maxLength(200)],
    });
  }

  search(): void {
    this.list.get();
  }

  clearFilters(): void {
    this.filterForm.reset({
      destinoId: '',
      categoria: null,
      palabrasClave: '',
    });
    this.list.get();
  }

  createExperience(): void {
    this.selectedExperienceId = undefined;
    this.form.reset({
      destinoId: '',
      titulo: '',
      contenido: '',
      valoracion: null,
      palabrasClave: '',
    });
    this.isModalOpen = true;
  }

  editExperience(id: string): void {
    this.experienciaService.get(id).subscribe((experience: ExperienciaDto) => {
      this.selectedExperienceId = id;
      this.form.patchValue({
        destinoId: experience.destinoId,
        titulo: experience.titulo,
        contenido: experience.contenido,
        valoracion: experience.valoracion,
        palabrasClave: experience.palabrasClave,
      });
      this.isModalOpen = true;
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const input: CreateUpdateExperienciaDto = {
      destinoId: this.form.value.destinoId,
      titulo: this.form.value.titulo,
      contenido: this.form.value.contenido,
      valoracion: this.form.value.valoracion,
      palabrasClave: this.form.value.palabrasClave || undefined,
    };

    const request = this.selectedExperienceId
      ? this.experienciaService.update(this.selectedExperienceId, input)
      : this.experienciaService.create(input);

    request.subscribe(() => {
      this.closeModal();
      this.list.get();
    });
  }

  deleteExperience(id: string): void {
    this.confirmationService
      .warn('¿Seguro que querés eliminar esta experiencia?', 'Confirmar eliminación')
      .subscribe(status => {
        if (status !== Confirmation.Status.confirm) {
          return;
        }
        this.experienciaService.delete(id).subscribe(() => this.list.get());
      });
  }

  closeModal(): void {
    this.isModalOpen = false;
    this.selectedExperienceId = undefined;
    this.form.reset();
  }

  getValoracionLabel(value?: number): string {
    return this.valoraciones.find(item => item.value === value)?.label ?? 'Sin valoración';
  }

  getDestinoNombre(id?: string): string {
    return this.destinos.find(d => d.id === id)?.nombre ?? '';
  }
}