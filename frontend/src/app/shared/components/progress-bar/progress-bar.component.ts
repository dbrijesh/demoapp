import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-progress-bar',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './progress-bar.component.html',
  styles: [`
    .progress-container {
      width: 100%;
    }
    .progress-track {
      width: 100%;
      height: 6px;
      background: #E5E7EB;
      border-radius: 3px;
      overflow: hidden;
    }
    .progress-fill {
      height: 100%;
      border-radius: 3px;
      transition: width 0.3s ease;
    }
    .progress-label {
      display: flex;
      justify-content: space-between;
      font-size: 11px;
      color: #6B7280;
      margin-bottom: 4px;
    }
  `]
})
export class ProgressBarComponent {
  @Input() value: number = 0;
  @Input() color: string = '#003087';
  @Input() showLabel: boolean = false;
  @Input() label: string = '';

  get clampedValue(): number {
    return Math.min(100, Math.max(0, this.value));
  }

  get fillColor(): string {
    if (this.color) return this.color;
    if (this.clampedValue >= 100) return '#059669';
    if (this.clampedValue >= 70) return '#003087';
    if (this.clampedValue >= 40) return '#D97706';
    return '#DC2626';
  }
}
