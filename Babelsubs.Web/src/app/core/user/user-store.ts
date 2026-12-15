import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { User } from './user';
import { UserProfile } from './models/user-profile';
import { tap, finalize, Observable, subscribeOn } from 'rxjs';
import { Auth } from '../auth/auth';

@Injectable({
  providedIn: 'root',
})
export class UserStore {
  private readonly user = inject(User);
  private readonly auth = inject(Auth);

  private readonly profileState = signal<UserProfile | null>(null);

  private readonly loadingState = signal(false);
  private readonly errorState = signal<string | null>(null);
  private readonly retryState = signal(0);


  readonly profile = this.profileState.asReadonly();
  readonly loading = this.loadingState.asReadonly();
  readonly error = this.errorState.asReadonly();

  readonly ready = computed(() => this.profile() !== null);

  constructor() {
    effect(onCleanup => {
      const account = this.auth.user();
      const ready = this.auth.ready();

      this.retryState();

      untracked(() => {
        this.profileState.set(null);
        this.errorState.set(null);

        if (!ready || !account) {
          this.loadingState.set(false);
          return;
        }

        this.loadingState.set(true);

        const subscription = this.user.ensureMe()
          .pipe(
            finalize(() => this.loadingState.set(false))
          )
          .subscribe({
            next: profile => {
              this.profileState.set(profile);
            },
            error: error => {
              console.error('Failed to load user profile', error);
              this.errorState.set('Failed to load user profile');
            }
          });

        onCleanup(() => {
          subscription.unsubscribe();
        });
      });
    });
  }

  retry(): void {
    this.retryState.update(value => value + 1);
  }
}
