import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, ActivatedRoute, Router } from '@angular/router';
import { ProjectService } from '../../../core/services/project.service';
import { AttachmentService } from '../../../core/services/attachment.service';
import { UserService } from '../../../core/services/user.service';
import { MilestoneService } from '../../../core/services/milestone.service';
import { TaskService } from '../../../core/services/task.service';
import { ToastService } from '../../../core/services/toast.service';
import { ProjectDetail, ProjectStats, Task, Milestone, Attachment, User } from '../../../core/models/models';
import { StatusBadgeComponent } from '../../../shared/components/status-badge/status-badge.component';
import { PriorityBadgeComponent } from '../../../shared/components/priority-badge/priority-badge.component';
import { ProgressBarComponent } from '../../../shared/components/progress-bar/progress-bar.component';
import { MilestoneFormComponent } from '../milestone-form/milestone-form.component';

type ActiveTab = 'overview' | 'tasks' | 'attachments';

@Component({
  selector: 'app-project-detail',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    StatusBadgeComponent,
    PriorityBadgeComponent,
    ProgressBarComponent,
    MilestoneFormComponent,
  ],
  templateUrl: './project-detail.component.html',
  styleUrls: ['./project-detail.component.scss']
})
export class ProjectDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private projectService = inject(ProjectService);
  private attachmentService = inject(AttachmentService);
  private userService = inject(UserService);
  private milestoneService = inject(MilestoneService);
  private taskService = inject(TaskService);
  private toast = inject(ToastService);

  projectId = signal('');
  loading = signal(true);
  error = signal('');
  project = signal<ProjectDetail | null>(null);
  stats = signal<ProjectStats | null>(null);
  users = signal<User[]>([]);
  attachments = signal<Attachment[]>([]);
  loadingAttachments = signal(false);

  activeTab = signal<ActiveTab>('overview');

  taskStatusFilter = signal('');
  taskAssigneeFilter = signal('');

  uploading = signal(false);
  uploadError = signal('');
  selectedUploaderId = signal('');

  // Milestone form
  showMilestoneForm = signal(false);
  editingMilestone = signal<Milestone | null>(null);

  // Delete project state
  deleting = signal(false);

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id') || '';
    this.projectId.set(id);
    this.loadProject(id);
    this.loadUsers();
  }

  loadProject(id: string): void {
    this.loading.set(true);
    this.error.set('');
    this.projectService.getProject(id).subscribe({
      next: (p) => {
        this.project.set(p);
        this.loading.set(false);
        this.loadStats(id);
      },
      error: (err) => {
        console.error('Error loading project', err);
        this.error.set('Failed to load project.');
        this.loading.set(false);
      }
    });
  }

  loadStats(id: string): void {
    this.projectService.getProjectStats(id).subscribe({
      next: (s) => this.stats.set(s),
      error: (err) => console.error('Error loading stats', err)
    });
  }

  loadUsers(): void {
    this.userService.getUsers().subscribe({
      next: (u) => {
        this.users.set(u);
        if (u.length > 0) this.selectedUploaderId.set(u[0].id);
      },
      error: () => {}
    });
  }

  loadAttachments(): void {
    this.loadingAttachments.set(true);
    this.attachmentService.getAttachments(this.projectId()).subscribe({
      next: (a) => {
        this.attachments.set(a);
        this.loadingAttachments.set(false);
      },
      error: (err) => {
        console.error('Error loading attachments', err);
        this.loadingAttachments.set(false);
      }
    });
  }

  setTab(tab: ActiveTab): void {
    this.activeTab.set(tab);
    if (tab === 'attachments' && this.attachments().length === 0) {
      this.loadAttachments();
    }
  }

  get filteredTasks(): Task[] {
    let tasks = this.project()?.tasks || [];
    const status = this.taskStatusFilter();
    const assignee = this.taskAssigneeFilter();
    if (status) tasks = tasks.filter(t => t.status === status);
    if (assignee) tasks = tasks.filter(t => t.assigneeId === assignee);
    return tasks;
  }

  getMilestoneProgress(m: Milestone): number {
    if (!m.taskCount) return 0;
    return Math.round((m.completedTaskCount / m.taskCount) * 100);
  }

  formatDate(d: string): string {
    if (!d) return '—';
    return new Date(d).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  getFileIcon(contentType: string): string {
    if (contentType.startsWith('image/')) return '🖼';
    if (contentType === 'application/pdf') return '📄';
    if (contentType.includes('word')) return '📝';
    if (contentType.includes('sheet') || contentType.includes('excel')) return '📊';
    if (contentType.includes('zip') || contentType.includes('tar')) return '🗜';
    return '📎';
  }

  triggerFileInput(): void {
    const el = document.getElementById('fileInput') as HTMLInputElement;
    if (el) el.click();
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.uploading.set(true);
    this.uploadError.set('');

    this.attachmentService.uploadAttachment(this.projectId(), file, this.selectedUploaderId()).subscribe({
      next: (att) => {
        this.attachments.update(list => [att, ...list]);
        this.uploading.set(false);
        this.toast.success(`"${att.fileName}" uploaded.`);
        input.value = '';
      },
      error: (err) => {
        console.error('Upload error', err);
        this.uploadError.set('Upload failed. Please try again.');
        this.uploading.set(false);
      }
    });
  }

  deleteAttachment(id: string): void {
    if (!confirm('Delete this attachment?')) return;
    this.attachmentService.deleteAttachment(id).subscribe({
      next: () => {
        this.attachments.update(list => list.filter(a => a.id !== id));
        this.toast.success('Attachment deleted.');
      },
      error: (err) => console.error('Delete error', err)
    });
  }

  editProject(): void {
    this.router.navigate(['/projects', this.projectId(), 'edit']);
  }

  deleteProject(): void {
    const name = this.project()?.name || 'this project';
    if (!confirm(`Delete "${name}"? This will permanently remove all tasks, milestones, and attachments.`)) return;
    this.deleting.set(true);
    this.projectService.deleteProject(this.projectId()).subscribe({
      next: () => {
        this.toast.success(`Project "${name}" deleted.`);
        this.router.navigate(['/projects']);
      },
      error: (err) => {
        console.error('Delete project error', err);
        this.toast.error('Failed to delete project.');
        this.deleting.set(false);
      }
    });
  }

  // ─── Milestone CRUD ───────────────────────────────────────────────────────

  openAddMilestone(): void {
    this.editingMilestone.set(null);
    this.showMilestoneForm.set(true);
  }

  openEditMilestone(m: Milestone): void {
    this.editingMilestone.set(m);
    this.showMilestoneForm.set(true);
  }

  onMilestoneFormClose(): void {
    this.showMilestoneForm.set(false);
    this.editingMilestone.set(null);
  }

  onMilestoneSaved(m: Milestone): void {
    if (this.editingMilestone()) {
      this.project.update(p => {
        if (!p) return p;
        return {
          ...p,
          milestones: p.milestones.map(x => x.id === m.id ? m : x)
        };
      });
    } else {
      this.project.update(p => {
        if (!p) return p;
        return { ...p, milestones: [...(p.milestones || []), m] };
      });
    }
    this.onMilestoneFormClose();
  }

  deleteMilestone(m: Milestone): void {
    if (!confirm(`Delete milestone "${m.name}"?`)) return;
    this.milestoneService.deleteMilestone(m.id).subscribe({
      next: () => {
        this.project.update(p => {
          if (!p) return p;
          return { ...p, milestones: p.milestones.filter(x => x.id !== m.id) };
        });
        this.toast.success(`Milestone "${m.name}" deleted.`);
      },
      error: (err) => {
        console.error('Delete milestone error', err);
        this.toast.error('Failed to delete milestone.');
      }
    });
  }

  // ─── Task delete ──────────────────────────────────────────────────────────

  deleteTask(task: Task, event: Event): void {
    event.stopPropagation();
    if (!confirm(`Delete task "${task.title}"?`)) return;
    this.taskService.deleteTask(task.id).subscribe({
      next: () => {
        this.project.update(p => {
          if (!p) return p;
          return { ...p, tasks: p.tasks.filter(t => t.id !== task.id) };
        });
        this.toast.success(`Task "${task.title}" deleted.`);
      },
      error: (err) => {
        console.error('Delete task error', err);
        this.toast.error('Failed to delete task.');
      }
    });
  }

  getStatsValue(key: string): number {
    const s = this.stats();
    if (!s) return 0;
    return (s as any)[key] || 0;
  }

  get today(): string {
    return new Date().toISOString().split('T')[0];
  }

  getAvatarColor(name: string): string {
    const colors = ['#003087','#7C3AED','#059669','#D97706','#DC2626','#0891B2','#BE185D'];
    let hash = 0;
    for (let i = 0; i < name.length; i++) hash = name.charCodeAt(i) + ((hash << 5) - hash);
    return colors[Math.abs(hash) % colors.length];
  }
}
