import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ProjectService } from '../../core/services/project.service';
import { TaskService } from '../../core/services/task.service';
import { UserService } from '../../core/services/user.service';
import { MilestoneService } from '../../core/services/milestone.service';
import { Project, Task, Milestone, User } from '../../core/models/models';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { ProgressBarComponent } from '../../shared/components/progress-bar/progress-bar.component';

interface StatCard {
  label: string;
  value: number;
  subtitle: string;
  colorClass: string;
  icon: string;
}

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent, ProgressBarComponent],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.scss']
})
export class DashboardComponent implements OnInit {
  private projectService = inject(ProjectService);
  private taskService = inject(TaskService);
  private userService = inject(UserService);
  private milestoneService = inject(MilestoneService);

  loading = signal(true);
  error = signal('');

  projects = signal<Project[]>([]);
  tasks = signal<Task[]>([]);
  users = signal<User[]>([]);
  milestones = signal<Milestone[]>([]);

  statCards = signal<StatCard[]>([]);
  recentProjects = signal<Project[]>([]);
  upcomingMilestones = signal<Milestone[]>([]);

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.loading.set(true);
    this.error.set('');

    let loaded = 0;
    const checkDone = () => {
      loaded++;
      if (loaded >= 3) {
        this.computeStats();
        this.loading.set(false);
      }
    };

    this.projectService.getProjects().subscribe({
      next: (projects) => {
        this.projects.set(projects);
        checkDone();
      },
      error: (err) => {
        console.error('Error loading projects', err);
        this.projects.set([]);
        checkDone();
      }
    });

    this.taskService.getTasks().subscribe({
      next: (tasks) => {
        this.tasks.set(tasks);
        checkDone();
      },
      error: (err) => {
        console.error('Error loading tasks', err);
        this.tasks.set([]);
        checkDone();
      }
    });

    this.userService.getUsers().subscribe({
      next: (users) => {
        this.users.set(users);
        checkDone();
      },
      error: (err) => {
        console.error('Error loading users', err);
        this.users.set([]);
        checkDone();
      }
    });
  }

  computeStats(): void {
    const projects = this.projects();
    const tasks = this.tasks();
    const users = this.users();

    const activeProjects = projects.filter(p => p.status === 'Active').length;
    const activeTasks = tasks.filter(t => t.status !== 'Done').length;
    const today = new Date().toISOString().split('T')[0];
    const overdue = tasks.filter(t => t.dueDate && t.dueDate < today && t.status !== 'Done').length;

    this.statCards.set([
      {
        label: 'Total Projects',
        value: projects.length,
        subtitle: `${activeProjects} active`,
        colorClass: 'stat-primary',
        icon: 'folder'
      },
      {
        label: 'Active Tasks',
        value: activeTasks,
        subtitle: `${tasks.filter(t => t.status === 'InProgress').length} in progress`,
        colorClass: 'stat-blue',
        icon: 'task'
      },
      {
        label: 'Overdue Items',
        value: overdue,
        subtitle: overdue > 0 ? 'Needs attention' : 'All on track',
        colorClass: overdue > 0 ? 'stat-danger' : 'stat-success',
        icon: 'alert'
      },
      {
        label: 'Team Members',
        value: users.length,
        subtitle: `${users.filter(u => u.isActive).length} active`,
        colorClass: 'stat-purple',
        icon: 'users'
      }
    ]);

    const recent = [...projects]
      .sort((a, b) => new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime())
      .slice(0, 5);
    this.recentProjects.set(recent);

    // Load upcoming milestones from API
    this.milestoneService.getAllMilestones().subscribe({
      next: (milestones) => {
        const upcoming = milestones
          .filter(m => m.status !== 'Completed' && m.dueDate >= today)
          .sort((a, b) => a.dueDate.localeCompare(b.dueDate))
          .slice(0, 5);
        this.upcomingMilestones.set(upcoming);
      },
      error: () => {
        this.upcomingMilestones.set([]);
      }
    });
  }

  getProgressValue(project: Project): number {
    if (!project.taskCount) return 0;
    return Math.round((project.completedTaskCount / project.taskCount) * 100);
  }

  getDaysUntil(dateStr: string): number {
    const diff = new Date(dateStr).getTime() - Date.now();
    return Math.ceil(diff / (1000 * 60 * 60 * 24));
  }

  getMilestoneProject(m: Milestone): string {
    const proj = this.projects().find(p => p.id === m.projectId);
    return proj ? proj.name : '';
  }
}
