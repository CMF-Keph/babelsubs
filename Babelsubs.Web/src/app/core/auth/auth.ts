import { computed, inject, Injectable, signal } from '@angular/core';
import { MsalService, MsalBroadcastService } from '@azure/msal-angular';
import { AccountInfo, InteractionStatus } from '@azure/msal-browser';
import { filter } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root',
})
export class Auth {
  private readonly msal = inject(MsalService);
  private readonly broadcast = inject(MsalBroadcastService);

  private readonly account = signal<AccountInfo | null>(null);
  private initialized = false;

  readonly user = this.account.asReadonly();

  readonly isAuthenticated = computed(
    () => this.account() !== null
  );

  readonly ready = signal(false);

  initialize(): void {
    if (this.initialized) return;

    this.initialized = true;

    this.msal.handleRedirectObservable().subscribe({
      next: result => {
        if (result?.account) {
          this.msal.instance.setActiveAccount(result.account);
        }

        this.syncAccount();
      },
      error: error => {
        console.error('Error de autenticación', error);
      }
    });

    this.broadcast.inProgress$
      .pipe(
        filter(status => status === InteractionStatus.None)
      )
      .subscribe(() => {
        this.syncAccount();
        this.ready.set(true);
      });
  }

  login(): void {
    this.msal.loginRedirect({
      scopes: [environment.auth.apiScope]
    }).subscribe();
  }

  logout(): void {
    this.msal.logoutRedirect({
      account: this.account() ?? undefined
    }).subscribe();
  }

  private syncAccount(): void {
    const instance = this.msal.instance;

    const account =
      instance.getActiveAccount() ??
      instance.getAllAccounts()[0] ??
      null;

    instance.setActiveAccount(account);

    this.account.set(account);
  }
}
