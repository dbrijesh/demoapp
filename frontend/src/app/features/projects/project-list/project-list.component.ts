import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ProjectService } from '../../../core/services/project.service';
import { Project, ProjectStatus } from '../../../core/models/models';
import { StatusBadgeComponent } from '../../../shared/components/status-badge/status-badge.component';
import { ProgressBarComponent } from '../../../shared/components/progress-bar/progress-bar.component';

type FilterTab = 'All' | ProjectStatus;

@Component({
  selector: 'app-project-list',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, StatusBadgeComponent, ProgressBarComponent],
  templateUrl: './project-list.component.html',
  styleUrls: ['./project-list.component.scss']
})
export class ProjectListComponent implements OnInit {
  private projectService = inject(ProjectService);

  loading = signal(true);
  error = signal('');
  projects = signal<Project[]>([]);
  activeFilter = signal<FilterTab>('All');
  searchQuery = signal('');

  tabs: FilterTab[] = ['All', 'Active', 'Planning', 'Completed', 'OnHold', 'Cancelled'];

  filteredProjects = computed(() => {
    let list = this.projects();
    const filter = this.activeFilter();
    const q = this.searchQuery().toLowerCase().trim();

    if (filter !== 'All') {
      list = list.filter(p => p.status === filter);
    }

    if (q) {
      list = list.filter(p =>
        p.name.toLowerCase().includes(q) ||
        p.description.toLowerCase().includes(q) ||
        p.ownerName.toLowerCase().includes(q)
      );
    }

    return list;
  });

  ngOnInit(): void {
    this.loadProjects();
  }

  loadProjects(): void {
    this.loading.set(true);
    this.error.set('');
    this.projectService.getProjects().subscribe({
      next: (projects) => {
        this.projects.set(projects);
        this.loading.set(false);
      },
      error: (err) => {
        console.error('Error loading projects', err);
        this.error.set('Failed to load projects. Please try again.');
        this.loading.set(false);
      }
    });
  }

  setFilter(tab: FilterTab): void {
    this.activeFilter.set(tab);
  }

  onSearch(value: string): void {
    this.searchQuery.set(value);
  }

  getProgress(project: Project): number {
    if (!project.taskCount) return 0;
    return Math.round((project.completedTaskCount / project.taskCount) * 100);
  }

  formatDate(dateStr: string): string {
    if (!dateStr) return '—';
    return new Date(dateStr).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
  }

  getTabLabel(tab: FilterTab): string {
    const map: Record<string, string> = { 'OnHold': 'On Hold' };
    return map[tab] || tab;
  }

  getTabCount(tab: FilterTab): number {
    if (tab === 'All') return this.projects().length;
    return this.projects().filter(p => p.status === tab).length;
  }
}
