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
  readonly userStore = inject(UserStore);
  readonly auth = inject(Auth);

  private readonly router = inject(Router);

  constructor() {
    effect(() => {
      if (this.userStore.ready()) {
        void this.router.navigate(['/dashboard'], {
          replaceUrl: true
        });
      }
    });
  }
}