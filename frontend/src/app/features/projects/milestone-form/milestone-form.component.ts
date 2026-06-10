import { Component, OnInit, Input, Output, EventEmitter, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MilestoneService } from '../../../core/services/milestone.service';
import { ToastService } from '../../../core/services/toast.service';
import { Milestone } from '../../../core/models/models';

@Component({
  selector: 'app-milestone-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './milestone-form.component.html',
  styleUrls: ['./milestone-form.component.scss']
})
export class MilestoneFormComponent implements OnInit {
  @Input() milestone: Milestone | null = null;
  @Input() projectId: string = '';
  @Output() saved = new EventEmitter<Milestone>();
  @Output() cancelled = new EventEmitter<void>();

  private fb = inject(FormBuilder);
  private milestoneService = inject(MilestoneService);
  private toast = inject(ToastService);

  loading = signal(false);
  error = signal('');

  statusOptions = ['Pending', 'InProgress', 'Completed', 'Missed'];

  form: FormGroup = this.fb.group({
    name: ['', [Validators.required, Validators.minLength(2)]],
    description: [''],
    dueDate: ['', Validators.required],
    status: ['Pending', Validators.required],
  });

  get isEdit(): boolean {
    return !!this.milestone;
  }

  ngOnInit(): void {
    if (this.milestone) {
      this.form.patchValue({
        name: this.milestone.name,
        description: this.milestone.description,
        dueDate: this.milestone.dueDate?.slice(0, 10),
        status: this.milestone.status,
      });
    }
  }

  getStatusLabel(s: string): string {
    const map: Record<string, string> = { InProgress: 'In Progress' };
    return map[s] || s;
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set('');

    const value = this.form.value;

    const obs$ = this.isEdit
      ? this.milestoneService.updateMilestone(this.milestone!.id, value)
      : this.milestoneService.createMilestone(this.projectId, value);

    obs$.subscribe({
      next: (m) => {
        this.loading.set(false);
        this.toast.success(this.isEdit ? 'Milestone updated.' : 'Milestone created.');
        this.saved.emit(m);
      },
      error: (err) => {
        console.error(err);
        this.error.set('Failed to save milestone. Please try again.');
        this.loading.set(false);
      }
    });
  }

  close(): void {
    this.cancelled.emit();
  }

  isInvalid(field: string): boolean {
    const c = this.form.get(field);
    return !!(c && c.invalid && (c.dirty || c.touched));
  }
}
