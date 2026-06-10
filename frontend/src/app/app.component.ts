import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterOutlet, RouterModule, Router, NavigationEnd } from '@angular/router';
import { filter } from 'rxjs/operators';
import { NavbarComponent } from './shared/components/navbar/navbar.component';
import { SidebarComponent } from './shared/components/sidebar/sidebar.component';
import { ToastComponent } from './shared/components/toast/toast.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterModule, NavbarComponent, SidebarComponent, ToastComponent],
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.scss']
})
export class AppComponent {
  sidebarOpen = signal(true);
  pageTitle = signal('Dashboard');

  private routeTitles: Record<string, string> = {
    '/dashboard': 'Dashboard',
    '/projects': 'Projects',
    '/tasks': 'Task Board',
    '/users': 'Team Members',
  };

  constructor(private router: Router) {
    this.router.events.pipe(
      filter(e => e instanceof NavigationEnd)
    ).subscribe((e: any) => {
      const url = e.urlAfterRedirects;
      const found = Object.entries(this.routeTitles).find(([key]) => url.startsWith(key));
      if (found) {
        this.pageTitle.set(found[1]);
      } else if (url.includes('/edit')) {
        this.pageTitle.set('Edit Project');
      } else if (url.includes('/new')) {
        this.pageTitle.set('New Project');
      } else if (url.includes('/projects/')) {
        this.pageTitle.set('Project Details');
      }
    });
  }

  toggleSidebar(): void {
    this.sidebarOpen.update(v => !v);
  }
}
