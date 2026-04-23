import { CommonModule } from '@angular/common';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Component, OnDestroy, OnInit, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

interface LoginResponse {
  token: string;
  userName: string;
  fullName: string;
  role: string;
  expiresAtUtc: string;
}

interface InventoryItem {
  id: number;
  name: string;
  category: string;
  quantity: number;
  unit: string;
  expiryDate: string;
  supplierName: string;
  storageZone: string;
  minimumThreshold: number;
  lastRestockedAt: string;
  isHazardous: boolean;
}

@Component({
  selector: 'app-root',
  imports: [CommonModule, FormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit, OnDestroy {
  private readonly apiUrl = 'http://localhost:5227/api';
  private readonly sessionStorageKey = 'inventorymanagement.session';
  private refreshTimerId: number | null = null;

  protected readonly userName = signal('headchef');
  protected readonly password = signal('Pass@123');
  protected readonly status = signal('Use seeded credentials, then load role-based dashboard data.');

  protected readonly token = signal('');
  protected readonly role = signal('');
  protected readonly fullName = signal('');

  protected readonly inventory = signal<InventoryItem[]>([]);
  protected readonly lowStockItems = signal<InventoryItem[]>([]);
  protected readonly expiryItems = signal<InventoryItem[]>([]);
  protected readonly users = signal<any[]>([]);
  protected readonly report = signal<any | null>(null);

  protected readonly removeItemId = signal(1);
  protected readonly removeQuantity = signal(1);
  protected readonly removeNotes = signal('Kitchen usage');

  protected readonly deliveryItemId = signal(1);
  protected readonly deliveryQuantity = signal(5);
  protected readonly deliveryExpiry = signal(new Date(Date.now() + 5 * 24 * 60 * 60 * 1000).toISOString().slice(0, 10));
  protected readonly deliveryNotes = signal('Weekly delivery batch');

  protected readonly isHeadChef = computed(() => this.role() === 'HeadChef');
  protected readonly isDelivery = computed(() => this.role() === 'DeliveryPerson');
  protected readonly isNormalUser = computed(() => this.role() === 'NormalUser');
  protected readonly isHSO = computed(() => this.role() === 'HealthAndSafetyOfficer');

  constructor(private readonly http: HttpClient) {}

  ngOnInit(): void {
    this.restoreSession();
  }

  ngOnDestroy(): void {
    this.stopAutoRefresh();
  }

  protected login(): void {
    this.status.set('Signing in...');

    this.http.post<LoginResponse>(`${this.apiUrl}/auth/login`, {
      userName: this.userName(),
      password: this.password()
    }).subscribe({
      next: (res) => {
        this.token.set(res.token);
        this.role.set(res.role);
        this.fullName.set(res.fullName);
        this.persistSession(res);
        this.status.set(`Logged in as ${res.fullName} (${res.role}).`);
        this.loadDashboard();
        this.startAutoRefresh();
      },
      error: (error) => {
        this.status.set(error?.error ?? 'Login failed.');
      }
    });
  }

  protected logout(): void {
    this.stopAutoRefresh();
    localStorage.removeItem(this.sessionStorageKey);
    this.token.set('');
    this.role.set('');
    this.fullName.set('');
    this.inventory.set([]);
    this.lowStockItems.set([]);
    this.expiryItems.set([]);
    this.users.set([]);
    this.report.set(null);
    this.status.set('Logged out.');
  }

  protected loadDashboard(): void {
    if (!this.token()) {
      return;
    }

    this.loadInventory();

    if (this.isHeadChef() || this.isHSO()) {
      this.loadLowStock();
      this.loadExpiry();
      this.loadReport();
    }

    if (this.isHeadChef()) {
      this.loadUsers();
    }
  }

  protected loadInventory(): void {
    this.http.get<InventoryItem[]>(`${this.apiUrl}/inventory`, { headers: this.authHeaders() }).subscribe({
      next: (data) => this.inventory.set(data),
      error: () => this.status.set('Unable to load inventory.')
    });
  }

  protected loadLowStock(): void {
    this.http.get<InventoryItem[]>(`${this.apiUrl}/inventory/low-stock`, { headers: this.authHeaders() }).subscribe({
      next: (data) => this.lowStockItems.set(data)
    });
  }

  protected loadExpiry(): void {
    this.http.get<InventoryItem[]>(`${this.apiUrl}/inventory/expiry-alerts`, { headers: this.authHeaders() }).subscribe({
      next: (data) => this.expiryItems.set(data)
    });
  }

  protected loadUsers(): void {
    this.http.get<any[]>(`${this.apiUrl}/users`, { headers: this.authHeaders() }).subscribe({
      next: (data) => this.users.set(data)
    });
  }

  protected loadReport(): void {
    this.http.get<any>(`${this.apiUrl}/reports/summary`, { headers: this.authHeaders() }).subscribe({
      next: (data) => this.report.set(data)
    });
  }

  protected removeStock(): void {
    this.http.post(`${this.apiUrl}/inventory/remove`, {
      itemId: Number(this.removeItemId()),
      quantity: Number(this.removeQuantity()),
      notes: this.removeNotes()
    }, { headers: this.authHeaders() }).subscribe({
      next: () => {
        this.status.set('Stock removal recorded.');
        this.loadDashboard();
      },
      error: () => this.status.set('Stock removal failed.')
    });
  }

  protected recordDelivery(): void {
    this.http.post(`${this.apiUrl}/inventory/delivery`, {
      itemId: Number(this.deliveryItemId()),
      quantity: Number(this.deliveryQuantity()),
      expiryDate: this.deliveryExpiry(),
      notes: this.deliveryNotes()
    }, { headers: this.authHeaders() }).subscribe({
      next: () => {
        this.status.set('Delivery recorded.');
        this.loadDashboard();
      },
      error: () => this.status.set('Delivery update failed.')
    });
  }

  protected runWeeklyReorder(): void {
    this.http.post(`${this.apiUrl}/reorder/run-weekly`, {}, { headers: this.authHeaders() }).subscribe({
      next: () => {
        this.status.set('Weekly reorder completed and submitted to suppliers.');
        this.loadDashboard();
      },
      error: () => this.status.set('Weekly reorder failed.')
    });
  }

  private authHeaders(): HttpHeaders {
    return new HttpHeaders({ Authorization: `Bearer ${this.token()}` });
  }

  private startAutoRefresh(): void {
    this.stopAutoRefresh();
    this.refreshTimerId = window.setInterval(() => {
      this.loadDashboard();
    }, 5000);
  }

  private stopAutoRefresh(): void {
    if (this.refreshTimerId === null) {
      return;
    }

    window.clearInterval(this.refreshTimerId);
    this.refreshTimerId = null;
  }

  private persistSession(loginResponse: LoginResponse): void {
    const session = {
      token: loginResponse.token,
      role: loginResponse.role,
      fullName: loginResponse.fullName,
      userName: loginResponse.userName,
      expiresAtUtc: loginResponse.expiresAtUtc
    };

    localStorage.setItem(this.sessionStorageKey, JSON.stringify(session));
    this.userName.set(loginResponse.userName);
  }

  private restoreSession(): void {
    const raw = localStorage.getItem(this.sessionStorageKey);
    if (!raw) {
      return;
    }

    try {
      const session = JSON.parse(raw) as {
        token: string;
        role: string;
        fullName: string;
        userName: string;
        expiresAtUtc: string;
      };

      if (!session.token || !session.expiresAtUtc) {
        localStorage.removeItem(this.sessionStorageKey);
        return;
      }

      const isExpired = new Date(session.expiresAtUtc).getTime() <= Date.now();
      if (isExpired) {
        localStorage.removeItem(this.sessionStorageKey);
        this.status.set('Previous session expired. Please sign in again.');
        return;
      }

      this.token.set(session.token);
      this.role.set(session.role);
      this.fullName.set(session.fullName);
      this.userName.set(session.userName);
      this.status.set(`Session restored for ${session.fullName} (${session.role}).`);
      this.loadDashboard();
      this.startAutoRefresh();
    } catch {
      localStorage.removeItem(this.sessionStorageKey);
    }
  }
}
