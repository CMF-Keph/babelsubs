import { UserStore } from '@/app/core/user/user-store';
import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-private',
  imports: [RouterOutlet],
  templateUrl: './private.html',
  styleUrl: './private.css',
})
export class Private {
  readonly userStore = inject(UserStore);
}
