import { BrowserCacheLocation, InteractionType, PublicClientApplication } from '@azure/msal-browser';
import { MsalGuardConfiguration, MsalInterceptorConfiguration } from '@azure/msal-angular';

import { environment } from '@/environments/environment';

export function msalInstanceFactory(): PublicClientApplication {
  return new PublicClientApplication({
    
    auth: {
      clientId: environment.auth.clientId,
      authority: `https://${environment.auth.tenantName}.ciamlogin.com/${environment.auth.tenantId}/`,
      knownAuthorities: [`https://${environment.auth.tenantName}.ciamlogin.com/`, `https://${environment.auth.tenantId}.ciamlogin.com/`],
      redirectUri: 'http://localhost:4200/redirect',
      postLogoutRedirectUri: 'http://localhost:4200/',
    },
    cache: {
      cacheLocation: BrowserCacheLocation.SessionStorage,
    }
  });
}

export function msalGuardConfigFactory(): MsalGuardConfiguration {
  return {
    interactionType: InteractionType.Redirect,
    authRequest: {
      scopes: [environment.auth.apiScope],
    }
  };
}

export function msalInterceptorConfigFactory(): MsalInterceptorConfiguration {
  return {
    interactionType: InteractionType.Redirect,
    protectedResourceMap: new Map([
      [
        `${environment.apiUrl}/Projects`,
        [{ httpMethod: 'GET', scopes: [environment.auth.apiScope] }]
      ],
      [
        `${environment.apiUrl}/Projects/*/members`,
        [{ httpMethod: 'POST', scopes: [environment.auth.apiScope] }]
      ],
      [
        `${environment.apiUrl}/Projects/*/members/*`,
        [{ httpMethod: 'DELETE', scopes: [environment.auth.apiScope] }]
      ],
      [
        `${environment.apiUrl}/Projects/*`,
        [
          { httpMethod: 'GET', scopes: [environment.auth.apiScope] },
          { httpMethod: 'PUT', scopes: [environment.auth.apiScope] },
          { httpMethod: 'DELETE', scopes: [environment.auth.apiScope] }
        ]
      ],
      [
        `${environment.apiUrl}/api/*`,
         [environment.auth.apiScope],
      ]
    ])
  }
}

