import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TaskService } from '../../../core/services/task.service';
import { ProjectService } from '../../../core/services/project.service';
import { Task, Project, TaskStatus } from '../../../core/models/models';
import { PriorityBadgeComponent } from '../../../shared/components/priority-badge/priority-badge.component';
import { TaskFormComponent } from '../task-form/task-form.component';

interface KanbanColumn {
  status: TaskStatus;
  label: string;
  color: string;
  bgColor: string;
}

@Component({
  selector: 'app-task-board',
  standalone: true,
  imports: [CommonModule, RouterModule, PriorityBadgeComponent, TaskFormComponent],
  templateUrl: './task-board.component.html',
  styleUrls: ['./task-board.component.scss']
})
export class TaskBoardComponent implements OnInit {
  private taskService = inject(TaskService);
  private projectService = inject(ProjectService);

  loading = signal(true);
  error = signal('');
  tasks = signal<Task[]>([]);
  projects = signal<Project[]>([]);
  selectedProjectId = signal('');
  showTaskForm = signal(false);
  editingTask = signal<Task | null>(null);

  columns: KanbanColumn[] = [
    { status: 'Todo', label: 'Todo', color: '#6B7280', bgColor: '#F3F4F6' },
    { status: 'InProgress', label: 'In Progress', color: '#1D4ED8', bgColor: '#EFF6FF' },
    { status: 'InReview', label: 'In Review', color: '#6B21A8', bgColor: '#F5F3FF' },
    { status: 'Done', label: 'Done', color: '#059669', bgColor: '#F0FDF4' },
    { status: 'Blocked', label: 'Blocked', color: '#DC2626', bgColor: '#FEF2F2' },
  ];

  filteredTasks = computed(() => {
    const projectId = this.selectedProjectId();
    const allTasks = this.tasks();
    if (!projectId) return allTasks;
    return allTasks.filter(t => t.projectId === projectId);
  });

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.loading.set(true);
    let done = 0;
    const check = () => { if (++done >= 2) this.loading.set(false); };

    this.taskService.getTasks().subscribe({
      next: (t) => { this.tasks.set(t); check(); },
      error: (err) => { console.error(err); this.error.set('Failed to load tasks.'); check(); }
    });

    this.projectService.getProjects().subscribe({
      next: (p) => { this.projects.set(p); check(); },
      error: (err) => { console.error(err); check(); }
    });
  }

  getColumnTasks(status: TaskStatus): Task[] {
    return this.filteredTasks().filter(t => t.status === status);
  }

  openNewTask(): void {
    this.editingTask.set(null);
    this.showTaskForm.set(true);
  }

  openEditTask(task: Task): void {
    this.editingTask.set(task);
    this.showTaskForm.set(true);
  }

  onFormClose(): void {
    this.showTaskForm.set(false);
    this.editingTask.set(null);
  }

  onTaskSaved(task: Task): void {
    if (this.editingTask()) {
      this.tasks.update(list => list.map(t => t.id === task.id ? task : t));
    } else {
      this.tasks.update(list => [task, ...list]);
    }
    this.showTaskForm.set(false);
    this.editingTask.set(null);
  }

  deleteTask(task: Task, event: Event): void {
    event.stopPropagation();
    if (!confirm(`Delete task "${task.title}"?`)) return;
    this.taskService.deleteTask(task.id).subscribe({
      next: () => {
        this.tasks.update(list => list.filter(t => t.id !== task.id));
      },
      error: (err) => console.error('Delete task error', err)
    });
  }

  getAvatarColor(name: string): string {
    const colors = ['#003087', '#7C3AED', '#059669', '#D97706', '#DC2626', '#0891B2', '#BE185D'];
    let hash = 0;
    for (let i = 0; i < name.length; i++) hash = name.charCodeAt(i) + ((hash << 5) - hash);
    return colors[Math.abs(hash) % colors.length];
  }

  isOverdue(task: Task): boolean {
    if (!task.dueDate || task.status === 'Done') return false;
    return task.dueDate < new Date().toISOString().split('T')[0];
  }

  formatDate(d: string): string {
    if (!d) return '';
    return new Date(d).toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
  }
}
