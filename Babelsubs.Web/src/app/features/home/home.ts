import { Component, DestroyRef, effect, inject, signal, untracked } from '@angular/core';
import { Auth } from '@core/auth/auth';
import { Router } from '@angular/router';
import { UserStore } from '@/app/core/user/user-store';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

@Component({
  selector: 'app-home',
  imports: [],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  readonly auth = inject(Auth);
  private readonly router = inject(Router);
  private readonly userStore = inject(UserStore); 
  private readonly destroyRef = inject(DestroyRef);

  private initializing = false;

  readonly error = signal<string | null>(null);

  constructor() {
    effect(() => {
      if(this.auth.ready() &&
       this.auth.isAuthenticated()) {
        untracked(() => this.initializeUser());
      }
    });
  }
  
  initializeUser(): void {
    if (this.initializing) return;

    this.initializing = true;
    this.error.set(null);

    this.userStore.initialize()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          void this.router.navigate(['/dashboard']);
        },
        error: () => {
          this.initializing = false;
          this.error.set(
            'No se ha podido cargar el perfil'
          );
        }
      });
  }
}