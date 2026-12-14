import { UserProfile } from '@/app/core/user/models/user-profile';
import { User } from '@/app/core/user/user';
import { Component, inject, OnInit, signal } from '@angular/core';

@Component({
  selector: 'app-dashboard',
  imports: [],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements OnInit {
  private readonly user = inject(User);  

  readonly profile = signal<UserProfile | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.user.getMe().subscribe({
      next: profile => {
        this.profile.set(profile);
        this.loading.set(false);
      },
      error: err => {
        this.error.set(`Error loading user profile: ${err.status}`);
        this.loading.set(false);
      }
    });
  }
}
