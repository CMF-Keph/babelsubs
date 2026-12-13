import { Component, OnInit } from '@angular/core';
import { broadcastResponseToMainFrame } from '@azure/msal-browser/redirect-bridge';

@Component({
  selector: 'app-redirect',
  standalone: true,
  template: `<p>Redirecting...</p>`,
})
export class Redirect implements OnInit {

  ngOnInit(): void {
    broadcastResponseToMainFrame()
      .catch(console.error);
  }
}