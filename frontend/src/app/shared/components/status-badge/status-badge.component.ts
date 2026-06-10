import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './status-badge.component.html',
  styles: [`
    .badge {
      display: inline-flex;
      align-items: center;
      padding: 2px 8px;
      border-radius: 10px;
      font-size: 11px;
      font-weight: 600;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      white-space: nowrap;
    }
    .badge-gray { background: #F3F4F6; color: #6B7280; }
    .badge-green { background: #D1FAE5; color: #065F46; }
    .badge-yellow { background: #FEF3C7; color: #92400E; }
    .badge-blue { background: #DBEAFE; color: #1E40AF; }
    .badge-navy { background: #EFF6FF; color: #003087; }
    .badge-red { background: #FEE2E2; color: #991B1B; }
    .badge-purple { background: #F3E8FF; color: #6B21A8; }
    .badge-orange { background: #FED7AA; color: #92400E; }
  `]
})
export class StatusBadgeComponent {
  @Input() status: string = '';

  get badgeClass(): string {
    const map: Record<string, string> = {
      'Planning': 'badge-gray',
      'Active': 'badge-green',
      'OnHold': 'badge-yellow',
      'Completed': 'badge-navy',
      'Cancelled': 'badge-red',
      'Todo': 'badge-gray',
      'InProgress': 'badge-blue',
      'InReview': 'badge-purple',
      'Done': 'badge-green',
      'Blocked': 'badge-red',
      'Pending': 'badge-gray',
      'Missed': 'badge-red',
    };
    return map[this.status] || 'badge-gray';
  }

  get displayText(): string {
    const map: Record<string, string> = {
      'OnHold': 'On Hold',
      'InProgress': 'In Progress',
      'InReview': 'In Review',
    };
    return map[this.status] || this.status;
  }
}
