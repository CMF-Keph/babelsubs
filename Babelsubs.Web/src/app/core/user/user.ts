import { environment } from '@/environments/environment';
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { UserProfile } from './models/user-profile';
import { Observable } from 'rxjs';


@Injectable({
  providedIn: 'root',
})
export class User {
  private readonly http = inject(HttpClient);

  private readonly apiUrl = `${environment.apiUrl}/api/users`;

  ensureMe(): Observable<UserProfile> {
    return this.http.post<UserProfile>(
      `${this.apiUrl}/me`,
      null
    )
  }

  getMe(): Observable<UserProfile> {
    return this.http.get<UserProfile>(
      `${this.apiUrl}/me`
    )
  };
}
