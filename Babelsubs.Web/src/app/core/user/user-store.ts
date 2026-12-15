import { inject, Injectable, signal } from '@angular/core';
import { User } from './user';
import { UserProfile } from './models/user-profile';
import { tap, finalize, Observable } from 'rxjs';
import { VoidExpr } from '@angular/compiler';

@Injectable({
  providedIn: 'root',
})
export class UserStore {
  private readonly user = inject(User);
  
  private readonly profileState = signal<UserProfile | null>(null);
  private readonly loadingState = signal(false);

  readonly profile = this.profileState.asReadonly();
  readonly loading = this.loadingState.asReadonly();

  initialize(): Observable<UserProfile> {
    this.loadingState.set(true);

    return this.user.ensureMe().pipe(
      tap(profile => this.profileState.set(profile)),
      finalize(() => this.loadingState.set(false))
    );
  }

  clear(): void {
    this.profileState.set(null);
  }
}
