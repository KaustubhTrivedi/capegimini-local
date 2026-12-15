import { Component, inject, OnInit, signal } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';

type Health = 'checking' | 'healthy' | 'down';

interface ServiceStatus {
  name: string;
  url: string;
  health: Health;
}

const SERVICES: Pick<ServiceStatus, 'name' | 'url'>[] = [
  { name: 'Identity', url: '/api/auth/health' },
  { name: 'Employees', url: '/api/employees/health' },
  { name: 'Projects', url: '/api/projects/health' },
  { name: 'Attendance', url: '/api/attendance/health' },
  { name: 'Leaves', url: '/api/leaves/health' },
];

@Component({
  selector: 'app-status-page',
  templateUrl: './status.html',
  styleUrl: './status.scss',
})
export class StatusPage implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly services = signal<ServiceStatus[]>(
    SERVICES.map((s) => ({ ...s, health: 'checking' })),
  );

  ngOnInit(): void {
    this.refresh();
  }

  refresh(): void {
    const headers = new HttpHeaders({ 'X-Skip-Error-Page': '1' });
    for (const service of SERVICES) {
      this.set(service.name, 'checking');
      this.http.get(service.url, { headers, responseType: 'text' }).subscribe({
        next: () => this.set(service.name, 'healthy'),
        error: () => this.set(service.name, 'down'),
      });
    }
  }

  private set(name: string, health: Health): void {
    this.services.update((list) => list.map((s) => (s.name === name ? { ...s, health } : s)));
  }
}
