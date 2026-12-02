import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { UserProfileService } from '../../proxy/users/user-profile.service';
import type { PublicUserProfileDto } from '../../proxy/users/models';

@Component({
  selector: 'app-public-user-profile',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './public-user-profile.component.html'
})
export class PublicUserProfileComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly userProfileService = inject(UserProfileService);

  profile: PublicUserProfileDto | null = null;
  loading = true;
  errorMessage = '';

  ngOnInit(): void {
    const userId = this.route.snapshot.paramMap.get('id');
    if (!userId) {
      this.errorMessage = 'No se indicó el usuario.';
      this.loading = false;
      return;
    }

    this.userProfileService.getPublicProfile(userId).subscribe({
      next: profile => {
        this.profile = profile;
        this.loading = false;
      },
      error: err => {
        this.errorMessage = err.error?.error?.message ?? 'No se pudo cargar el perfil público.';
        this.loading = false;
      }
    });
  }

  handleImageError(event: Event): void {
    (event.target as HTMLImageElement).src = this.defaultAvatarUrl();
  }

  getAvatarUrl(): string {
    return this.profile?.fotoPerfilUrl || this.defaultAvatarUrl();
  }

  private defaultAvatarUrl(): string {
    const nombre = `${this.profile?.nombre ?? ''} ${this.profile?.apellido ?? ''}`.trim() || 'Usuario';
    return `https://ui-avatars.com/api/?name=${encodeURIComponent(nombre)}&background=a8beb9&color=fff&size=160&bold=true`;
  }
}
