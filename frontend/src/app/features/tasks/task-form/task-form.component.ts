import { Component, OnInit, Input, Output, EventEmitter, inject, signal, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { TaskService } from '../../../core/services/task.service';
import { MilestoneService } from '../../../core/services/milestone.service';
import { UserService } from '../../../core/services/user.service';
import { Task, Project, Milestone, User } from '../../../core/models/models';

@Component({
  selector: 'app-task-form',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './task-form.component.html',
  styleUrls: ['./task-form.component.scss']
})
export class TaskFormComponent implements OnInit, OnChanges {
  @Input() task: Task | null = null;
  @Input() projects: Project[] = [];
  @Output() saved = new EventEmitter<Task>();
  @Output() cancelled = new EventEmitter<void>();

  private fb = inject(FormBuilder);
  private taskService = inject(TaskService);
  private milestoneService = inject(MilestoneService);
  private userService = inject(UserService);

  loading = signal(false);
  error = signal('');
  users = signal<User[]>([]);
  milestones = signal<Milestone[]>([]);

  form: FormGroup = this.fb.group({
    projectId: ['', Validators.required],
    milestoneId: [''],
    title: ['', [Validators.required, Validators.minLength(2)]],
    description: [''],
    status: ['Todo', Validators.required],
    priority: ['Medium', Validators.required],
    assigneeId: [''],
    dueDate: [''],
  });

  statusOptions = ['Todo', 'InProgress', 'InReview', 'Done', 'Blocked'];
  priorityOptions = ['Low', 'Medium', 'High', 'Critical'];

  get isEdit(): boolean {
    return !!this.task;
  }

  ngOnInit(): void {
    this.loadUsers();
    if (this.task) {
      this.patchForm();
    }
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['task'] && this.task) {
      this.patchForm();
      if (this.task.projectId) {
        this.loadMilestones(this.task.projectId);
      }
    }
  }

  patchForm(): void {
    if (!this.task) return;
    this.form.patchValue({
      projectId: this.task.projectId,
      milestoneId: this.task.milestoneId || '',
      title: this.task.title,
      description: this.task.description,
      status: this.task.status,
      priority: this.task.priority,
      assigneeId: this.task.assigneeId || '',
      dueDate: this.task.dueDate?.slice(0, 10) || '',
    });
  }

  loadUsers(): void {
    this.userService.getUsers().subscribe({
      next: (u) => this.users.set(u),
      error: () => {}
    });
  }

  loadMilestones(projectId: string): void {
    if (!projectId) {
      this.milestones.set([]);
      return;
    }
    this.milestoneService.getMilestones(projectId).subscribe({
      next: (m) => this.milestones.set(m),
      error: () => this.milestones.set([])
    });
  }

  onProjectChange(event: Event): void {
    const projectId = (event.target as HTMLSelectElement).value;
    this.form.patchValue({ milestoneId: '' });
    this.loadMilestones(projectId);
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set('');

    const value = this.form.value;
    const project = this.projects.find(p => p.id === value.projectId);
    const user = this.users().find(u => u.id === value.assigneeId);
    const milestone = this.milestones().find(m => m.id === value.milestoneId);

    const payload = {
      ...value,
      projectName: project?.name || '',
      assigneeName: user?.fullName || '',
      milestoneName: milestone?.name || '',
    };

    const obs$ = this.isEdit
      ? this.taskService.updateTask(this.task!.id, payload)
      : this.taskService.createTask(payload);

    obs$.subscribe({
      next: (task) => {
        this.loading.set(false);
        this.saved.emit(task);
      },
      error: (err) => {
        console.error(err);
        this.error.set('Failed to save task. Please try again.');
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

  getStatusLabel(s: string): string {
    const map: Record<string, string> = { InProgress: 'In Progress', InReview: 'In Review' };
    return map[s] || s;
  }
}
