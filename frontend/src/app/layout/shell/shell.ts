import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatMenuModule } from '@angular/material/menu';
import { MatSidenav, MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { UserRole } from '../../core/models/auth.models';

interface NavItem {
  label: string;
  icon: string;
  route: string;
  roles: UserRole[];   // who sees this menu entry
}

// The single source of truth for the menu. To add a page, add a line here.
const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', icon: 'dashboard', route: '/dashboard', roles: ['Manager', 'Coordinator', 'Worker'] },
  { label: 'Tasks', icon: 'assignment', route: '/tasks', roles: ['Manager', 'Coordinator'] },
  { label: 'My tasks', icon: 'assignment_ind', route: '/tasks', roles: ['Worker'] },
  { label: 'Customers', icon: 'groups', route: '/customers', roles: ['Manager', 'Coordinator'] },
    { label: 'Team', icon: 'engineering', route: '/team', roles: ['Manager', 'Coordinator'] },
  { label: 'Companies', icon: 'business', route: '/admin/companies', roles: ['Admin'] }
];

@Component({
  selector: 'app-shell',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatSidenavModule,
    MatToolbarModule,
    MatListModule,
    MatIconModule,
    MatButtonModule,
    MatMenuModule,
    MatDividerModule
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.scss'
})
export class Shell {
  protected readonly auth = inject(AuthService);
  private readonly breakpoints = inject(BreakpointObserver);

  // true on phones and small tablets: the menu then slides over the page instead of sitting beside it.
  protected readonly isMobile = toSignal(
    this.breakpoints.observe('(max-width: 899px)').pipe(map(result => result.matches)),
    { initialValue: false }
  );

  protected readonly navItems = computed(() =>
    NAV_ITEMS.filter(item => item.roles.some(role => this.auth.hasRole(role)))
  );

  protected readonly roleLabel = this.auth.roleLabel;

  protected closeOnMobile(sidenav: MatSidenav): void {
    if (this.isMobile()) {
      void sidenav.close();
    }
  }
}