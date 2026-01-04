import { Component } from '@angular/core';
import { ChatShellComponent } from './features/chat/components/chat-shell/chat-shell.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [ChatShellComponent],
  template: '<app-chat-shell></app-chat-shell>',
  styles: []
})
export class AppComponent {
  title = 'SALT Tax Optimization AI';
}
