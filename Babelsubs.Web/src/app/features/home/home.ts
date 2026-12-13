import { Component, effect, inject, OnInit } from '@angular/core';
import { Auth } from '../../core/auth/auth';
import { Router } from '@angular/router';

@Component({
  selector: 'app-home',
  imports: [],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  readonly auth = inject(Auth);
  readonly router = inject(Router);

  constructor() {
    effect(() => {
      if(this.auth.ready() && this.auth.isAuthenticated()) {
        this.router.navigate(['/dashboard']);
      }
    });
  }
}
