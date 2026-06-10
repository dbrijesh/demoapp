import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-priority-badge',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './priority-badge.component.html',
  styles: [`
    .badge {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 2px 8px;
      border-radius: 10px;
      font-size: 11px;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      white-space: nowrap;
    }
    .badge-red { background: #FEE2E2; color: #991B1B; }
    .badge-orange { background: #FED7AA; color: #92400E; }
    .badge-yellow { background: #FEF3C7; color: #92400E; }
    .badge-gray { background: #F3F4F6; color: #6B7280; }
    .dot {
      width: 6px;
      height: 6px;
      border-radius: 50%;
      flex-shrink: 0;
    }
    .dot-red { background: #DC2626; }
    .dot-orange { background: #EA580C; }
    .dot-yellow { background: #D97706; }
    .dot-gray { background: #9CA3AF; }
  `]
})
export class PriorityBadgeComponent {
  @Input() priority: string = '';

  get badgeClass(): string {
    const map: Record<string, string> = {
      'Critical': 'badge-red',
      'High': 'badge-orange',
      'Medium': 'badge-yellow',
      'Low': 'badge-gray',
    };
    return map[this.priority] || 'badge-gray';
  }

  get dotClass(): string {
    const map: Record<string, string> = {
      'Critical': 'dot-red',
      'High': 'dot-orange',
      'Medium': 'dot-yellow',
      'Low': 'dot-gray',
    };
    return map[this.priority] || 'dot-gray';
  }
}
