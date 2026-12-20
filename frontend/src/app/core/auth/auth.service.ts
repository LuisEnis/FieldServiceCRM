import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, finalize, firstValueFrom, shareReplay, tap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse, AuthUser, ChangePasswordRequest, LoginRequest, UserRole } from '../models/auth.models';

// What we keep in the browser between visits. The access token is NOT stored: it only lives in memory.
interface StoredSession {
  refreshToken: string;
  user: AuthUser;
}

const STORAGE_KEY = 'fieldservice.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly apiUrl = `${environment.apiUrl}/auth`;

  private accessToken: string | null = null;
  private refreshInFlight: Observable<AuthResponse> | null = null;

  private readonly currentUser = signal<AuthUser | null>(null);

  // Read-only views for the rest of the app.
  readonly user = this.currentUser.asReadonly();
  readonly isLoggedIn = computed(() => this.currentUser() !== null);
  
  readonly isAdmin = computed(() => this.hasRole('Admin'));

  // The top person of a company: the only one who can manage the team.
  readonly isManager = computed(() => this.hasRole('Manager'));
  readonly isCoordinator = computed(() => this.hasRole('Coordinator'));

  // A manager or a coordinator: they run the company's customers, tasks and dashboards.
  readonly canManageWork = computed(() => this.isManager() || this.isCoordinator());

  readonly isWorker = computed(() => this.hasRole('Worker'));

  readonly roleLabel = computed(() =>
    this.isAdmin()
      ? 'Admin'
      : this.isManager()
        ? 'Manager'
        : this.isCoordinator()
          ? 'Coordinator'
          : 'Worker'
  );

  hasRole(role: UserRole): boolean {
    return this.currentUser()?.roles.includes(role) ?? false;
  }

  getAccessToken(): string | null {
    return this.accessToken;
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${this.apiUrl}/login`, request)
      .pipe(tap(response => this.startSession(response)));
  }

    // The server ends every other session of this user and sends fresh tokens, so this device stays signed in.
  changePassword(request: ChangePasswordRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${this.apiUrl}/change-password`, request)
      .pipe(tap(response => this.startSession(response)));
  }

  // Trades the saved refresh token for a new access token (and a new refresh token).
  // If two parts of the app ask at the same moment, they share ONE request: a second request
  // with the same token would look like a stolen token to the server and end the session.
  refresh(): Observable<AuthResponse> {
    if (this.refreshInFlight) {
      return this.refreshInFlight;
    }

    const refreshToken = this.readStoredSession()?.refreshToken;
    if (!refreshToken) {
      return throwError(() => new Error('There is no session to refresh.'));
    }

    this.refreshInFlight = this.http
      .post<AuthResponse>(`${this.apiUrl}/refresh`, { refreshToken })
      .pipe(
        tap(response => this.startSession(response)),
        finalize(() => (this.refreshInFlight = null)),
        shareReplay(1)
      );

    return this.refreshInFlight;
  }

  logout(): void {
    const refreshToken = this.readStoredSession()?.refreshToken;

    this.clearSession();
    void this.router.navigate(['/login']);

    // Tell the server to end this session. If that fails (for example offline), the local logout still stands.
    if (refreshToken) {
      this.http.post(`${this.apiUrl}/logout`, { refreshToken }).subscribe({ error: () => {} });
    }
  }

  // Runs once when the app starts: if the user was logged in last time, get a fresh access token now.
  async initialize(): Promise<void> {
    if (!this.readStoredSession()) {
      return;
    }

    try {
      await firstValueFrom(this.refresh());
    } catch (error) {
      // The server rejected the saved session (expired, logged out elsewhere, user deactivated): forget it.
      // Any other failure, such as having no network, keeps it, so a worker who opens the app
      // without signal isn't signed out for good.
      if (error instanceof HttpErrorResponse && (error.status === 400 || error.status === 401)) {
        this.clearSession();
      }
    }
  }

  private startSession(response: AuthResponse): void {
    this.accessToken = response.accessToken;
    this.currentUser.set(response.user);
    this.saveStoredSession({ refreshToken: response.refreshToken, user: response.user });
  }

  private clearSession(): void {
    this.accessToken = null;
    this.currentUser.set(null);
    localStorage.removeItem(STORAGE_KEY);
  }

  private readStoredSession(): StoredSession | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      return raw ? (JSON.parse(raw) as StoredSession) : null;
    } catch {
      return null;
    }
  }

  private saveStoredSession(session: StoredSession): void {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }
}