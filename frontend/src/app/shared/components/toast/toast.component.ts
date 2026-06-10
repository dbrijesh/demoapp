import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ToastService } from '../../../core/services/toast.service';

@Component({
  selector: 'app-toast',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './toast.component.html',
  styles: [`
    .toast-container {
      position: fixed;
      bottom: 24px;
      right: 24px;
      z-index: 9999;
      display: flex;
      flex-direction: column;
      gap: 8px;
      pointer-events: none;
    }
    .toast {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 12px 16px;
      border-radius: 4px;
      box-shadow: 0 4px 12px rgba(0,0,0,0.15);
      font-size: 14px;
      font-weight: 500;
      color: white;
      pointer-events: all;
      animation: slideIn 0.2s ease-out;
      min-width: 260px;
      max-width: 400px;
    }
    .toast-success { background: #059669; }
    .toast-error   { background: #DC2626; }
    .toast-info    { background: #003087; }
    .toast-close {
      margin-left: auto;
      background: none;
      border: none;
      color: rgba(255,255,255,0.8);
      cursor: pointer;
      font-size: 16px;
      padding: 0;
      line-height: 1;
      flex-shrink: 0;
    }
    .toast-close:hover { color: white; }
    @keyframes slideIn {
      from { opacity: 0; transform: translateX(20px); }
      to   { opacity: 1; transform: translateX(0); }
    }
  `]
})
export class ToastComponent {
  toastService = inject(ToastService);

  dismiss(id: number): void {
    this.toastService.remove(id);
  }
}
